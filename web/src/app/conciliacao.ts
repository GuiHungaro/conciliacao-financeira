import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, switchMap } from 'rxjs';

export type Situacao = 'Conciliada' | 'Divergente' | 'SemPar';
export type Motivo =
  | 'ValorDiferente'
  | 'DataForaDaJanela'
  | 'Duplicada'
  | 'SomenteNoBanco'
  | 'SomenteNoSistema';

export interface Movimento {
  idExterno: string;
  data: string;
  documento: string;
  descricao: string;
  valor: number;
}

export interface Item {
  id: string;
  situacao: Situacao;
  motivo: Motivo | null;
  regra: string;
  extrato: Movimento | null;
  lancamento: Movimento | null;
  justificativa: string | null;
  resolvidaEm: string | null;
}

export interface Total {
  quantidade: number;
  valor: number;
}

export interface Conciliacao {
  id: string;
  criadaEm: string;
  resumo: { conciliado: Total; divergente: Total; resolvido: Total; semPar: Total };
  itens: Item[];
}

@Injectable({ providedIn: 'root' })
export class ConciliacaoApi {
  private readonly http = inject(HttpClient);

  /** Vem nula (204) quando ainda não há conciliação. */
  ultima(): Observable<Conciliacao | null> {
    return this.http.get<Conciliacao | null>('/api/conciliacoes/ultima');
  }

  importarEConciliar(de: string, ate: string): Observable<Conciliacao> {
    return this.http
      .post('/api/extrato/importacoes', { de, ate })
      .pipe(switchMap(() => this.http.post<Conciliacao>('/api/conciliacoes', null)));
  }

  /** Resolve e devolve a conciliação inteira, para o resumo vir sempre calculado pela API. */
  resolver(conciliacaoId: string, itemId: string, justificativa: string): Observable<Conciliacao> {
    return this.http
      .post(`/api/conciliacoes/${conciliacaoId}/itens/${itemId}/resolucao`, { justificativa })
      .pipe(switchMap(() => this.http.get<Conciliacao>(`/api/conciliacoes/${conciliacaoId}`)));
  }
}
