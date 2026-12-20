using ELabel.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Net.Codecrete.QrCodeGenerator;
using System.Text;

namespace ELabel.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize()]
    public class QrCodeController : Controller
    {
        private readonly ILogger<QrCodeController> _logger;

        public QrCodeController(ILogger<QrCodeController> logger)
        {
            _logger = logger;
        }

        // GET: QrCode/Download
        public IActionResult Download([FromQuery] string content, [FromQuery] string filename = "qrcode", [FromQuery] string format = "svg")
        {
            if (string.IsNullOrWhiteSpace(content))
            {
                return NotFound();
            }

            string? extension = NormalizeFormat(format);

            if (extension == null)
            {
                return BadRequest($"Unknown format '{format}'. Use svg, png or jpeg.");
            }

            QrCode qr;
            try
            {
                qr = QrCode.EncodeText(content, QrCode.Ecc.Medium);
            }
            catch (DataTooLongException e)
            {
                _logger.LogInformation(e, "QR code refused: content of {ContentLength} characters is too long", content.Length);
                return BadRequest("The content is too long for a QR code.");
            }

            return extension switch
            {
                "png" => File(qr.ToPng(10, 4), "image/png", filename + ".png"),
                "jpeg" => File(qr.ToJpeg(10, 4), "image/jpeg", filename + ".jpeg"),
                _ => File(Encoding.UTF8.GetBytes(qr.ToSvgString(4)), ContentTypes.Svg, filename + ".svg")
            };
        }

        internal static string? NormalizeFormat(string? format)
        {
            return format?.ToLowerInvariant() switch
            {
                null or "" or "svg" => "svg",
                "png" => "png",
                "jpeg" or "jpg" => "jpeg",
                _ => null
            };
        }
    }
}
