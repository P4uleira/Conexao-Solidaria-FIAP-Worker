using System.Text;
using System.Text.Json;
using ConexaoSolidaria.Contracts;
using ConexaoSolidaria.Worker;

namespace ConexaoSolidaria.Worker.Tests;

public class LeitorDeEventoTests
{
    [Fact]
    public void Le_o_mesmo_evento_que_a_api_publica()
    {
        var evento = new DoacaoRecebidaEvent(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 50.25m,
            DateTimeOffset.UtcNow);
        var corpo = JsonSerializer.SerializeToUtf8Bytes(evento, JsonSerializerOptions.Web);

        Assert.True(LeitorDeEvento.TentarLer(corpo, out var lido));
        Assert.Equal(evento, lido);
    }

    [Theory]
    [InlineData("isto não é json")]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("""{"doacaoId":"0198c0a0-0000-7000-8000-000000000001","valor":10}""")]
    public void Recusa_mensagem_invalida(string corpo) =>
        Assert.False(LeitorDeEvento.TentarLer(Encoding.UTF8.GetBytes(corpo), out _));
}
