using CreditoService.Api.Models;
using CreditoService.Api.Services;
using CreditoService.Domain;
using Microsoft.AspNetCore.Mvc;

namespace CreditoService.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CreditosController : ControllerBase
{
    private readonly ICreditoRepository _repository;
    private readonly ICreditoMessagingService _messaging;

    public CreditosController(ICreditoRepository repository, ICreditoMessagingService messaging)
    {
        _repository = repository;
        _messaging = messaging;
    }

    [HttpPost("integrar-credito-constituido")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    public async Task<IActionResult> IntegrarCreditoConstituidoAsync([FromBody] IEnumerable<CreditoDto> creditosDto, CancellationToken cancellationToken)
    {
        await _messaging.PublishCreditosAsync(creditosDto, cancellationToken);
        return Accepted(new { success = true });
    }

    [HttpGet("{numeroNfse}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByNumeroNfseAsync(string numeroNfse, CancellationToken cancellationToken)
    {
        var creditos = await _repository.GetByNumeroNfseAsync(numeroNfse, cancellationToken);
        if (creditos.Count == 0)
        {
            return NotFound();
        }

        await _messaging.PublishConsultaEventoAsync("NFS-e", numeroNfse, cancellationToken);

        var result = creditos.Select(ToDto);
        return Ok(result);
    }

    [HttpGet("credito/{numeroCredito}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByNumeroCreditoAsync(string numeroCredito, CancellationToken cancellationToken)
    {
        var credito = await _repository.GetByNumeroCreditoAsync(numeroCredito, cancellationToken);
        if (credito is null)
        {
            return NotFound();
        }

        await _messaging.PublishConsultaEventoAsync("CREDITO", numeroCredito, cancellationToken);

        return Ok(ToDto(credito));
    }

    private static CreditoDto ToDto(Credito credito) =>
        new()
        {
            NumeroCredito = credito.NumeroCredito,
            NumeroNfse = credito.NumeroNfse,
            DataConstituicao = credito.DataConstituicao,
            ValorIssqn = credito.ValorIssqn,
            TipoCredito = credito.TipoCredito,
            SimplesNacional = credito.SimplesNacional ? "Sim" : "Não",
            Aliquota = credito.Aliquota,
            ValorFaturado = credito.ValorFaturado,
            ValorDeducao = credito.ValorDeducao,
            BaseCalculo = credito.BaseCalculo
        };
}


