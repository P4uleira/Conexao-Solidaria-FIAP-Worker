using ConexaoSolidaria.Contracts;
using ConexaoSolidaria.Worker.Dados;
using MongoDB.Driver;

namespace ConexaoSolidaria.Worker;

public class ProcessadorDeDoacao(BancoDeDoacoes banco, TimeProvider relogio)
{
    /// <summary>
    /// Grava a doação e soma o valor ao total da campanha na mesma transação.
    /// Devolve falso se a doação já tinha sido processada: o broker pode entregar a mesma
    /// mensagem mais de uma vez, e o valor só pode ser somado uma.
    /// </summary>
    public async Task<bool> ProcessarAsync(DoacaoRecebidaEvent e, CancellationToken ct)
    {
        var agora = relogio.GetUtcNow().UtcDateTime;
        var doacao = new Doacao
        {
            Id = e.DoacaoId,
            CampanhaId = e.CampanhaId,
            DoadorId = e.DoadorId,
            Valor = e.Valor,
            OcorridoEm = e.OcorridoEm.UtcDateTime,
            ProcessadoEm = agora,
        };
        var soma = Builders<TotalCampanha>.Update
            .Inc(t => t.ValorTotal, e.Valor)
            .Set(t => t.AtualizadoEm, agora);

        using var sessao = await banco.Cliente.StartSessionAsync(cancellationToken: ct);
        try
        {
            // WithTransaction repete sozinho os conflitos de escrita entre réplicas do Worker.
            return await sessao.WithTransactionAsync(async (s, token) =>
            {
                await banco.Doacoes.InsertOneAsync(s, doacao, cancellationToken: token);
                await banco.Totais.UpdateOneAsync(s, t => t.CampanhaId == e.CampanhaId, soma,
                    new UpdateOptions { IsUpsert = true }, token);
                return true;
            }, cancellationToken: ct);
        }
        catch (MongoWriteException ex) when (ex.WriteError?.Category == ServerErrorCategory.DuplicateKey)
        {
            // O _id da doação já existe. A transação foi desfeita e nada foi somado.
            // Confere antes de descartar, porque o upsert do total também pode gerar chave duplicada.
            if (await banco.Doacoes.Find(d => d.Id == e.DoacaoId).AnyAsync(ct))
                return false;
            throw;
        }
    }
}
