using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver;

namespace ConexaoSolidaria.Worker.Dados;

public class Doacao
{
    [BsonId, BsonGuidRepresentation(GuidRepresentation.Standard)]
    public Guid Id { get; set; }

    [BsonElement("campanhaId"), BsonGuidRepresentation(GuidRepresentation.Standard)]
    public Guid CampanhaId { get; set; }

    [BsonElement("doadorId"), BsonGuidRepresentation(GuidRepresentation.Standard)]
    public Guid DoadorId { get; set; }

    [BsonElement("valor"), BsonRepresentation(BsonType.Decimal128)]
    public decimal Valor { get; set; }

    [BsonElement("ocorridoEm")]
    public DateTime OcorridoEm { get; set; }

    [BsonElement("processadoEm")]
    public DateTime ProcessadoEm { get; set; }
}

public class TotalCampanha
{
    [BsonId, BsonGuidRepresentation(GuidRepresentation.Standard)]
    public Guid CampanhaId { get; set; }

    [BsonElement("valorTotal"), BsonRepresentation(BsonType.Decimal128)]
    public decimal ValorTotal { get; set; }

    [BsonElement("atualizadoEm")]
    public DateTime AtualizadoEm { get; set; }
}

/// <summary>Banco doacoes_db, de propriedade do Worker. Exige replica set por causa das transações.</summary>
public sealed class BancoDeDoacoes : IDisposable
{
    public BancoDeDoacoes(string connectionString)
    {
        var url = MongoUrl.Create(connectionString);
        if (string.IsNullOrEmpty(url.DatabaseName))
            throw new InvalidOperationException("ConnectionStrings__Doacoes deve incluir o nome do banco.");

        Cliente = new MongoClient(url);
        Banco = Cliente.GetDatabase(url.DatabaseName);
        Doacoes = Banco.GetCollection<Doacao>("doacoes");
        Totais = Banco.GetCollection<TotalCampanha>("totais_campanha");
    }

    public MongoClient Cliente { get; }
    public IMongoDatabase Banco { get; }
    public IMongoCollection<Doacao> Doacoes { get; }
    public IMongoCollection<TotalCampanha> Totais { get; }

    public void Dispose() => Cliente.Dispose();
}
