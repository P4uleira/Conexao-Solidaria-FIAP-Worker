using RabbitMQ.Client;

namespace ConexaoSolidaria.Contracts;

public class RabbitMqOptions
{
    public const string Secao = "RabbitMq";

    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 5672;
    public string User { get; set; } = "";
    public string Password { get; set; } = "";

    /// <summary>
    /// A recuperação automática fica desligada porque cada serviço decide como reconectar:
    /// a API na próxima doação, o Worker no seu próprio laço de consumo.
    /// </summary>
    public ConnectionFactory CriarFactory(string nomeDoServico) => new()
    {
        HostName = Host,
        Port = Port,
        UserName = User,
        Password = Password,
        ClientProvidedName = nomeDoServico,
        AutomaticRecoveryEnabled = false,
    };
}
