using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using ConexaoSolidaria.Contracts;

namespace ConexaoSolidaria.Worker;

public static class LeitorDeEvento
{
    /// <summary>Devolve falso para mensagens que nunca poderão ser processadas.</summary>
    public static bool TentarLer(ReadOnlySpan<byte> corpo, [NotNullWhen(true)] out DoacaoRecebidaEvent? evento)
    {
        try
        {
            evento = JsonSerializer.Deserialize<DoacaoRecebidaEvent>(corpo, JsonSerializerOptions.Web);
        }
        catch (JsonException)
        {
            evento = null;
        }

        return evento is not null
            && evento.DoacaoId != Guid.Empty
            && evento.CampanhaId != Guid.Empty
            && evento.DoadorId != Guid.Empty
            && evento.Valor > 0;
    }
}
