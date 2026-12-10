
using BistAnalytics.Repositories;
using Microsoft.AspNetCore.Mvc;

namespace BistAnalytics.Controllers;

[ApiController]
[Route("api/market")]
public sealed class MarketApiController : ControllerBase
{
    private readonly StockRepository _repository;

    public MarketApiController(StockRepository repository)
    {
        _repository = repository;
    }

    [HttpGet("stocks")]
    public async Task<IActionResult> GetStocks(
        CancellationToken cancellationToken)
    {
        var stocks =
            await _repository.GetAllAsync(cancellationToken);

        return Ok(stocks);
    }
}

