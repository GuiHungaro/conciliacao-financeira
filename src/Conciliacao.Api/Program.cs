using System.Text.Json.Serialization;
using Conciliacao.Api;
using Conciliacao.Api.Demonstracao;
using Conciliacao.Application;
using Conciliacao.Domain;
using Conciliacao.Domain.Regras;
using Conciliacao.Infrastructure;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton(new MotorDeConciliacao(MotorDeConciliacao.RegrasPadrao(JanelaDeDatas.Padrao)));
builder.Services.AddScoped<Importar>().AddScoped<Conciliar>().AddScoped<ResolverDivergencia>();

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<TratadorDeErros>();
builder.Services.AddHealthChecks().AddCheck<BancoDisponivel>("postgres");
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.MapOpenApi();
app.MapHealthChecks("/health");
app.MapConciliacao();

if (app.Configuration.GetValue<bool>("BancoDeDados:MigrarAoIniciar"))
{
    await using var escopo = app.Services.CreateAsyncScope();
    await escopo.ServiceProvider.GetRequiredService<ConciliacaoDbContext>().Database.MigrateAsync();
}

if (app.Environment.IsDevelopment())
{
    app.MapBancoSimulado();
    await app.CarregarLancamentosAsync();
}

app.Run();

public partial class Program;
