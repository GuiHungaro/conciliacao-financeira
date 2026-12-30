namespace Conciliacao.Domain;

/// <summary>O dado recebido não respeita uma regra do negócio.</summary>
public sealed class DadoInvalidoException(string mensagem) : Exception(mensagem);

/// <summary>A ação não cabe na situação atual do item.</summary>
public sealed class AcaoNaoPermitidaException(string mensagem) : Exception(mensagem);
