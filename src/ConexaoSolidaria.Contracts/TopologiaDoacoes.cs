using RabbitMQ.Client;

namespace ConexaoSolidaria.Contracts;

/// <summary>
/// Exchange e filas usadas pelos dois serviços. Os dois a declaram, então nenhuma
/// doação se perde se a API subir antes do Worker.
/// </summary>
public static class TopologiaDoacoes
{
    public const string Exchange = "doacoes.recebidas";
    public const string Fila = "doacoes.processamento";
    public const string FilaMortas = "doacoes.processamento.dlq";

    public static async Task DeclararAsync(IChannel canal, CancellationToken ct)
    {
        await canal.ExchangeDeclareAsync(Exchange, ExchangeType.Fanout, durable: true, cancellationToken: ct);

        await canal.QueueDeclareAsync(FilaMortas, durable: true, exclusive: false, autoDelete: false,
            cancellationToken: ct);

        await canal.QueueDeclareAsync(Fila, durable: true, exclusive: false, autoDelete: false,
            arguments: new Dictionary<string, object?>
            {
                ["x-dead-letter-exchange"] = "",
                ["x-dead-letter-routing-key"] = FilaMortas,
            },
            cancellationToken: ct);

        await canal.QueueBindAsync(Fila, Exchange, routingKey: "", cancellationToken: ct);
    }
}
