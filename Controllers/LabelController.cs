using ELabel.Data;
using ELabel.Labels;
using ELabel.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ELabel.Controllers
{
    [AllowAnonymous]
    public class LabelController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly LabelReader _labelReader;
        private readonly ILogger<LabelController> _logger;

        public LabelController(ApplicationDbContext context, LabelReader labelReader, ILogger<LabelController> logger)
        {
            _context = context;
            _labelReader = labelReader;
            _logger = logger;
        }

        // GET: l/code
        [Route("l/{code?}")]
        public async Task<IActionResult> Page(string code)
        {
            if (code == null || _context.Product == null)
            {
                return NotFound();
            }

            Guid? id = await _context.FindLabelProductIdAsync(code, HttpContext.RequestAborted);

            if (id == null)
            {
                return NotFound();
            }

            LabelDto? labelDto = (await _labelReader.ReadAsync(id.Value, HttpContext.RequestAborted))?.Label;

            if (labelDto == null)
            {
                return NotFound();
            }

            await RecordVisitAsync(id.Value);

            if (labelDto.Portability != null && !string.IsNullOrWhiteSpace(labelDto.Portability.RedirectUrl))
            {
                return Redirect(labelDto.Portability.RedirectUrl);
            }

            return View(labelDto);
        }

        private async Task RecordVisitAsync(Guid productId)
        {
            if (!LabelVisits.IsCountable(Request, User))
                return;

            try
            {
                await _context.RecordAsync(productId, DateOnly.FromDateTime(DateTime.UtcNow), HttpContext.RequestAborted);
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                // A visit that cannot be counted must never keep the visitor from the label.
                _logger.LogError(e, "Visit to the label of product {ProductId} could not be counted", productId);
            }
        }
    }
}
