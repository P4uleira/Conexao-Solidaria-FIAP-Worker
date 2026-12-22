using ConexaoSolidaria.Contracts;
using Microsoft.Extensions.Options;
using MongoDB.Driver;
using Prometheus;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace ConexaoSolidaria.Worker;

/// <summary>
/// Consome a fila e reconecta sozinho se o broker cair.
/// A confirmação (ack) só é enviada depois do commit.
/// </summary>
public class ConsumidorDeDoacoes(
    ProcessadorDeDoacao processador,
    IOptions<RabbitMqOptions> options,
    ILogger<ConsumidorDeDoacoes> logger) : BackgroundService
{
    private const int TentativasPorMensagem = 5;
    private static readonly TimeSpan EsperaParaReconectar = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan EsperaMaxima = TimeSpan.FromSeconds(30);

    private static readonly Counter Processadas = Metrics.CreateCounter(
        "doacoes_processadas_total", "Doações somadas ao total da campanha.");
    private static readonly Counter Duplicadas = Metrics.CreateCounter(
        "doacoes_duplicadas_total", "Mensagens repetidas, ignoradas sem somar de novo.");
    private static readonly Counter Falhas = Metrics.CreateCounter(
        "doacoes_falhas_total", "Mensagens enviadas para a fila de mortas.");

    private volatile bool _consumindo;

    public bool Consumindo => _consumindo;

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                await ConsumirAteCairAsync(ct);
                logger.LogWarning("Canal com o RabbitMQ fechado. Reconectando.");
            }
            catch (Exception ex) when (!ct.IsCancellationRequested)
            {
                logger.LogWarning(ex, "RabbitMQ indisponível. Nova tentativa em {Espera}.", EsperaParaReconectar);
            }
            finally
            {
                _consumindo = false;
            }

            await Task.Delay(EsperaParaReconectar, ct);
        }
    }

    private async Task ConsumirAteCairAsync(CancellationToken ct)
    {
        await using var conexao = await options.Value.CriarFactory("conexao-solidaria-worker").CreateConnectionAsync(ct);
        await using var canal = await conexao.CreateChannelAsync(cancellationToken: ct);
        await TopologiaDoacoes.DeclararAsync(canal, ct);
        await canal.BasicQosAsync(prefetchSize: 0, prefetchCount: 10, global: false, cancellationToken: ct);

        var fim = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        canal.ChannelShutdownAsync += (_, _) =>
        {
            fim.TrySetResult();
            return Task.CompletedTask;
        };

        var consumidor = new AsyncEventingBasicConsumer(canal);
        consumidor.UnregisteredAsync += (_, _) =>
        {
            fim.TrySetResult();
            return Task.CompletedTask;
        };
        consumidor.ReceivedAsync += (_, entrega) => TratarAsync(canal, entrega, ct);
        await canal.BasicConsumeAsync(TopologiaDoacoes.Fila, autoAck: false, consumidor, ct);

        _consumindo = true;
        logger.LogInformation("Consumindo a fila {Fila}.", TopologiaDoacoes.Fila);
        await fim.Task.WaitAsync(ct);
    }

    private async Task TratarAsync(IChannel canal, BasicDeliverEventArgs entrega, CancellationToken ct)
    {
        try
        {
            if (!LeitorDeEvento.TentarLer(entrega.Body.Span, out var evento))
            {
                logger.LogError("Mensagem {MessageId} inválida. Enviada para {Fila}.",
                    entrega.BasicProperties.MessageId, TopologiaDoacoes.FilaMortas);
                await DescartarAsync(canal, entrega, ct);
                return;
            }

            if (await ProcessarComRepeticaoAsync(evento, ct))
                await canal.BasicAckAsync(entrega.DeliveryTag, multiple: false, ct);
            else
                await DescartarAsync(canal, entrega, ct);
        }
        catch (Exception ex)
        {
            // Sem ack, o broker entrega a mensagem de novo quando o canal fechar.
            if (!ct.IsCancellationRequested)
                logger.LogWarning(ex, "Não foi possível confirmar a mensagem. Ela será entregue de novo.");
        }
    }

    private static async Task DescartarAsync(IChannel canal, BasicDeliverEventArgs entrega, CancellationToken ct)
    {
        // Sem requeue, o broker move a mensagem para a fila de mortas.
        await canal.BasicNackAsync(entrega.DeliveryTag, multiple: false, requeue: false, ct);
        Falhas.Inc();
    }

    /// <summary>
    /// Se o banco estiver fora do ar, espera e insiste sem limite: a doação é válida.
    /// Qualquer outro erro é repetido poucas vezes antes de a mensagem ser descartada.
    /// </summary>
    private async Task<bool> ProcessarComRepeticaoAsync(DoacaoRecebidaEvent evento, CancellationToken ct)
    {
        var espera = TimeSpan.FromSeconds(1);
        var errosNaoTransitorios = 0;

        while (true)
        {
            try
            {
                if (await processador.ProcessarAsync(evento, ct))
                {
                    Processadas.Inc();
                    logger.LogInformation("Doação {DoacaoId} de {Valor} somada à campanha {CampanhaId}.",
                        evento.DoacaoId, evento.Valor, evento.CampanhaId);
                }
                else
                {
                    Duplicadas.Inc();
                    logger.LogInformation("Doação {DoacaoId} já processada. Ignorada.", evento.DoacaoId);
                }

                return true;
            }
            catch (Exception ex) when (!ct.IsCancellationRequested)
            {
                if (!EhTransitorio(ex) && ++errosNaoTransitorios >= TentativasPorMensagem)
                {
                    logger.LogError(ex, "Doação {DoacaoId} falhou {Tentativas} vezes. Enviada para {Fila}.",
                        evento.DoacaoId, TentativasPorMensagem, TopologiaDoacoes.FilaMortas);
                    return false;
                }

                logger.LogWarning(ex, "Falha ao processar a doação {DoacaoId}. Nova tentativa em {Espera}.",
                    evento.DoacaoId, espera);
                await Task.Delay(espera, ct);
                espera = TimeSpan.FromSeconds(Math.Min(espera.TotalSeconds * 2, EsperaMaxima.TotalSeconds));
            }
        }
    }

    private static bool EhTransitorio(Exception ex) => ex is TimeoutException
        or MongoConnectionException
        or MongoNotPrimaryException
        or MongoNodeIsRecoveringException
        || ex is MongoException mongo
            && (mongo.HasErrorLabel("TransientTransactionError")
                || mongo.HasErrorLabel("UnknownTransactionCommitResult")
                || mongo.HasErrorLabel("RetryableWriteError"));
}
