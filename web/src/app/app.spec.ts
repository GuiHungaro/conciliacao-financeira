import { registerLocaleData } from '@angular/common';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import pt from '@angular/common/locales/pt';
import { LOCALE_ID } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { App } from './app';
import { Conciliacao } from './conciliacao';

registerLocaleData(pt);

const movimento = (idExterno: string, valor: number) => ({
  idExterno,
  data: '2026-11-03',
  documento: 'NF-1',
  descricao: `Movimento ${idExterno}`,
  valor,
});

const conciliacao = (resolvida = false): Conciliacao => ({
  id: 'c1',
  criadaEm: '2026-12-01T12:00:00Z',
  resumo: {
    conciliado: { quantidade: 1, valor: 1234.5 },
    divergente: { quantidade: resolvida ? 0 : 1, valor: resolvida ? 0 : 90 },
    resolvido: { quantidade: resolvida ? 1 : 0, valor: resolvida ? 90 : 0 },
    semPar: { quantidade: 1, valor: 12 },
  },
  itens: [
    { id: 'i1', situacao: 'Conciliada', motivo: null, regra: 'r', extrato: movimento('E1', 1234.5), lancamento: movimento('L1', 1234.5), justificativa: null, resolvidaEm: null },
    { id: 'i2', situacao: 'Divergente', motivo: 'ValorDiferente', regra: 'r', extrato: movimento('E2', 90), lancamento: movimento('L2', 100), justificativa: resolvida ? 'Desconto' : null, resolvidaEm: resolvida ? '2026-12-01T12:00:00Z' : null },
    { id: 'i3', situacao: 'SemPar', motivo: 'SomenteNoBanco', regra: 'r', extrato: movimento('E3', -12), lancamento: null, justificativa: null, resolvidaEm: null },
  ],
});

describe('App', () => {
  let tela: ComponentFixture<App>;
  let http: HttpTestingController;
  let pagina: HTMLElement;

  const botao = (nome: string) =>
    [...pagina.querySelectorAll('button')].find((b) => b.textContent!.includes(nome))!;
  const linhas = () => pagina.querySelectorAll('.lista article');

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [App],
      providers: [provideHttpClient(), provideHttpClientTesting(), { provide: LOCALE_ID, useValue: 'pt' }],
    });
    tela = TestBed.createComponent(App);
    http = TestBed.inject(HttpTestingController);
    pagina = tela.nativeElement;
  });

  afterEach(() => http.verify());

  async function abrirCom(corpo: Conciliacao) {
    http.expectOne('/api/conciliacoes/ultima').flush(corpo);
    await tela.whenStable();
  }

  it('mostra o resumo em reais e os dois lados de cada item', async () => {
    await abrirCom(conciliacao());

    expect(pagina.querySelector('.resumo')!.textContent).toContain('1.234,50');
    expect(linhas().length).toBe(3);
    expect(linhas()[2].textContent).toContain('Só no banco');
    expect(linhas()[2].textContent).toContain('Nada no sistema');
  });

  it('filtra por situação', async () => {
    await abrirCom(conciliacao());

    botao('Divergentes').click();
    await tela.whenStable();

    expect(linhas().length).toBe(1);
    expect(linhas()[0].textContent).toContain('Valor diferente');
  });

  it('resolve a divergência com a justificativa digitada', async () => {
    await abrirCom(conciliacao());
    botao('Resolver').click();
    await tela.whenStable();
    expect(botao('Salvar').disabled).toBe(true);

    const campo = pagina.querySelector('textarea')!;
    campo.value = 'Desconto';
    campo.dispatchEvent(new Event('input'));
    await tela.whenStable();
    botao('Salvar').click();

    const pedido = http.expectOne('/api/conciliacoes/c1/itens/i2/resolucao');
    expect(pedido.request.body).toEqual({ justificativa: 'Desconto' });
    pedido.flush({});
    http.expectOne('/api/conciliacoes/c1').flush(conciliacao(true));
    await tela.whenStable();

    expect(linhas()[1].textContent).toContain('Resolvida');
  });

  it('mostra a explicação da API quando o banco está fora do ar', async () => {
    await abrirCom(conciliacao());

    botao('Importar').click();
    http
      .expectOne('/api/extrato/importacoes')
      .flush({ detail: 'O banco não respondeu.' }, { status: 503, statusText: 'Service Unavailable' });
    await tela.whenStable();

    expect(pagina.querySelector('[role=alert]')!.textContent).toContain('O banco não respondeu.');
    expect(linhas().length).toBe(3);
  });

  it('convida a importar quando ainda não há conciliação', async () => {
    http.expectOne('/api/conciliacoes/ultima').flush(null, { status: 204, statusText: 'No Content' });
    await tela.whenStable();

    expect(pagina.textContent).toContain('Nenhuma conciliação ainda');
    expect(pagina.querySelector('[role=alert]')).toBeNull();
  });
});
