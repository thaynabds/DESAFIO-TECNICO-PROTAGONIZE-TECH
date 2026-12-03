using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProtagonizetechAPI.Controllers;
using ProtagonizetechAPI.Data;
using ProtagonizetechAPI.DTOs;
using ProtagonizetechAPI.Models;
using Xunit;

namespace ProtagonizetechAPI.Tests;

// Regras da API de tarefas com o banco em memória do Entity Framework (um banco novo por teste).
public class TarefasControllerTests
{
    private static TarefasController NovoController()
    {
        var opcoes = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new TarefasController(new AppDbContext(opcoes));
    }

    private static async Task<Tarefa> Criar(TarefasController c, string titulo, string status = "Pendente")
    {
        var resposta = await c.PostTarefa(new TarefaDto { Titulo = titulo, Descricao = "d", Status = status });
        return (Tarefa)Assert.IsType<CreatedAtActionResult>(resposta).Value!;
    }

    [Fact]
    public async Task CriaTarefaComTituloSemEspacosEDataDeCriacao()
    {
        var c = NovoController();
        var tarefa = await Criar(c, "  Estudar C#  ");
        Assert.True(tarefa.Id > 0);
        Assert.Equal("Estudar C#", tarefa.Titulo);
        Assert.True(tarefa.DataCriacao > DateTime.Now.AddMinutes(-1));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task RecusaTituloVazioOuSoComEspacos(string titulo)
    {
        var c = NovoController();
        var resposta = await c.PostTarefa(new TarefaDto { Titulo = titulo });
        Assert.IsType<BadRequestObjectResult>(resposta);
    }

    [Fact]
    public async Task RecusaStatusForaDePendenteOuConcluida()
    {
        var c = NovoController();
        var resposta = await c.PostTarefa(new TarefaDto { Titulo = "x", Status = "Feita" });
        Assert.IsType<BadRequestObjectResult>(resposta);
    }

    [Fact]
    public async Task ListaTodasOuFiltraPorStatus()
    {
        var c = NovoController();
        await Criar(c, "a");
        await Criar(c, "b", "Concluída");
        await Criar(c, "c");
        var todas = (List<Tarefa>)Assert.IsType<OkObjectResult>(await c.GetTarefas(null)).Value!;
        var pendentes = (List<Tarefa>)Assert.IsType<OkObjectResult>(await c.GetTarefas("Pendente")).Value!;
        Assert.Equal(3, todas.Count);
        Assert.Equal(2, pendentes.Count);
        Assert.All(pendentes, t => Assert.Equal("Pendente", t.Status));
    }

    [Fact]
    public async Task EditaTarefaExistenteERecusaEdicaoInvalida()
    {
        var c = NovoController();
        var tarefa = await Criar(c, "a");
        var ok = await c.PutTarefa(tarefa.Id, new TarefaDto { Titulo = "novo", Descricao = "nova", Status = "Concluída" });
        var editada = (Tarefa)Assert.IsType<OkObjectResult>(ok).Value!;
        Assert.Equal("novo", editada.Titulo);
        Assert.Equal("Concluída", editada.Status);
        Assert.IsType<BadRequestObjectResult>(await c.PutTarefa(tarefa.Id, new TarefaDto { Titulo = " " }));
        Assert.IsType<NotFoundObjectResult>(await c.PutTarefa(999, new TarefaDto { Titulo = "x" }));
    }

    [Fact]
    public async Task BuscaEExcluiPorIdEDevolve404QuandoNaoExiste()
    {
        var c = NovoController();
        var tarefa = await Criar(c, "a");
        Assert.IsType<OkObjectResult>(await c.GetTarefa(tarefa.Id));
        Assert.IsType<OkObjectResult>(await c.DeleteTarefa(tarefa.Id));
        Assert.IsType<NotFoundObjectResult>(await c.GetTarefa(tarefa.Id));
        Assert.IsType<NotFoundObjectResult>(await c.DeleteTarefa(tarefa.Id));
    }
}
