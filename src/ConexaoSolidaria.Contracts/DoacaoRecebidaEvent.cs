namespace ConexaoSolidaria.Contracts;

/// <summary>
/// Publicado pela API quando um doador envia uma intenção de doação válida.
/// Leva apenas identificadores: nenhum dado pessoal do doador passa pelo broker.
/// </summary>
public record DoacaoRecebidaEvent(
    Guid DoacaoId,
    Guid CampanhaId,
    Guid DoadorId,
    decimal Valor,
    DateTimeOffset OcorridoEm);
