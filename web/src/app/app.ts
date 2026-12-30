import { CurrencyPipe, DatePipe, NgTemplateOutlet, PercentPipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { Observable } from 'rxjs';
import { Conciliacao, ConciliacaoApi, Item, Motivo, Situacao } from './conciliacao';

type Filtro = Situacao | 'Todas';

const MOTIVOS: Record<Motivo, string> = {
  ValorDiferente: 'Valor diferente',
  DataForaDaJanela: 'Data fora da janela',
  Duplicada: 'Duplicada',
  SomenteNoBanco: 'Só no banco',
  SomenteNoSistema: 'Só no sistema',
};

@Component({
  selector: 'app-root',
  imports: [CurrencyPipe, DatePipe, NgTemplateOutlet, PercentPipe],
  templateUrl: './app.html',
  styleUrl: './app.css',
})
export class App {
  private readonly api = inject(ConciliacaoApi);

  protected readonly de = signal('2026-11-01');
  protected readonly ate = signal('2026-11-30');
  protected readonly conciliacao = signal<Conciliacao | null>(null);
  protected readonly filtro = signal<Filtro>('Todas');
  protected readonly ocupado = signal(true);
  protected readonly erro = signal('');
  protected readonly resolvendo = signal<string | null>(null);
  protected readonly justificativa = signal('');

  protected readonly filtros = computed(() => {
    const itens = this.conciliacao()?.itens ?? [];
    const contar = (s: Situacao) => itens.filter((i) => i.situacao === s).length;
    return [
      { valor: 'Todas' as Filtro, nome: 'Todas', quantidade: itens.length },
      { valor: 'Conciliada' as Filtro, nome: 'Conciliadas', quantidade: contar('Conciliada') },
      { valor: 'Divergente' as Filtro, nome: 'Divergentes', quantidade: contar('Divergente') },
      { valor: 'SemPar' as Filtro, nome: 'Sem par', quantidade: contar('SemPar') },
    ];
  });

  protected readonly itens = computed(() => {
    const filtro = this.filtro();
    const itens = this.conciliacao()?.itens ?? [];
    return filtro === 'Todas' ? itens : itens.filter((i) => i.situacao === filtro);
  });

  /** O que não pede mais nada de ninguém: a linha que achou o par e a divergência com justificativa. */
  protected readonly fechados = computed(() => {
    const resumo = this.conciliacao()?.resumo;
    return resumo ? resumo.conciliado.quantidade + resumo.resolvido.quantidade : 0;
  });

  constructor() {
    this.carregar(this.api.ultima());
  }

  protected conciliar(): void {
    this.carregar(this.api.importarEConciliar(this.de(), this.ate()));
  }

  protected abrir(item: Item): void {
    this.justificativa.set('');
    this.resolvendo.set(item.id);
  }

  protected resolver(item: Item): void {
    const id = this.conciliacao()?.id;
    const texto = this.justificativa().trim();
    if (id && texto) this.carregar(this.api.resolver(id, item.id, texto));
  }

  protected rotulo(item: Item): string {
    if (item.resolvidaEm) return 'Resolvida';
    return item.motivo ? MOTIVOS[item.motivo] : 'Conciliada';
  }

  protected diferenca(item: Item): number {
    return item.extrato && item.lancamento ? item.extrato.valor - item.lancamento.valor : 0;
  }

  protected texto(evento: Event): string {
    return (evento.target as HTMLInputElement | HTMLTextAreaElement).value;
  }

  private carregar(pedido: Observable<Conciliacao>): void {
    this.ocupado.set(true);
    this.erro.set('');
    pedido.subscribe({
      next: (conciliacao) => {
        this.conciliacao.set(conciliacao);
        this.resolvendo.set(null);
        this.ocupado.set(false);
      },
      error: (falha: HttpErrorResponse) => {
        const nadaAinda = falha.status === 404 && !this.conciliacao();
        if (!nadaAinda) {
          this.erro.set(falha.error?.detail ?? 'Não foi possível falar com o servidor. Tente de novo.');
        }
        this.ocupado.set(false);
      },
    });
  }
}
