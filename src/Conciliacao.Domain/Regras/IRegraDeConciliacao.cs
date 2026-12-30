namespace Conciliacao.Domain.Regras;

/// <summary>
/// O contrato de toda regra: olhar o que ainda está livre na mesa e registrar o que reconhecer.
/// A regra não sabe quais outras existem nem em que ordem rodam.
/// </summary>
public interface IRegraDeConciliacao
{
    string Nome { get; }
    void Aplicar(MesaDeConciliacao mesa);
}
