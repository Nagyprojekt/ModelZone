using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MODELZONE.API.Controllers;

[Route("api/[controller]")]
[ApiController]
[Authorize(Roles = "Admin")]
public class UploadsController : ControllerBase
{
    private const long MaxImageBytes = 2 * 1024 * 1024;

    private static readonly Dictionary<string, string> AllowedImageTypes =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["image/jpeg"] = ".jpg",
            ["image/png"] = ".png",
            ["image/webp"] = ".webp"
        };

    private readonly IConfiguration _configuration;
    private readonly IWebHostEnvironment _environment;

    public UploadsController(IConfiguration configuration, IWebHostEnvironment environment)
    {
        _configuration = configuration;
        _environment = environment;
    }

    // POST: api/uploads/product-image  (multipart/form-data, mező neve: file)
    // Visszaadja a kép elérési útját, amit a termék ImageUrl mezőjébe kell menteni.
    [HttpPost("product-image")]
    [RequestSizeLimit(MaxImageBytes + 64 * 1024)]
    public async Task<IActionResult> UploadProductImage(IFormFile? file)
    {
        if (file == null || file.Length == 0)
        {
            return BadRequest(new { message = "Nem érkezett képfájl." });
        }

        if (file.Length > MaxImageBytes)
        {
            return BadRequest(new { message = "A kép legfeljebb 2 MB méretű lehet." });
        }

        if (!AllowedImageTypes.TryGetValue(file.ContentType, out var extension))
        {
            return BadRequest(new { message = "Csak JPG, PNG vagy WebP formátumú kép tölthető fel." });
        }

        // A fájl tartalmát is ellenőrizzük, nem csak a kliens által megadott típust.
        var header = new byte[12];

        try
        {
            await using var readStream = file.OpenReadStream();
            await readStream.ReadExactlyAsync(header, 0, header.Length);
        }
        catch (EndOfStreamException)
        {
            return BadRequest(new { message = "A fájl nem érvényes képfájl." });
        }

        if (!MatchesImageSignature(extension, header))
        {
            return BadRequest(new { message = "A fájl tartalma nem egyezik a kép típusával." });
        }

        var folder = Path.Combine(
            UploadSettings.GetRootPath(_configuration, _environment),
            "products");

        Directory.CreateDirectory(folder);

        // Véletlenszerű fájlnév: nem lehet felülírni mást, és a kliens fájlneve sem számít.
        var fileName = $"{Guid.NewGuid():N}{extension}";

        await using (var target = System.IO.File.Create(Path.Combine(folder, fileName)))
        {
            await file.CopyToAsync(target);
        }

        return Ok(new { url = $"/uploads/products/{fileName}" });
    }

    private static bool MatchesImageSignature(string extension, byte[] header)
    {
        return extension switch
        {
            ".jpg" => header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
            ".png" => header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47,
            ".webp" => header[0] == 'R' && header[1] == 'I' && header[2] == 'F' && header[3] == 'F'
                       && header[8] == 'W' && header[9] == 'E' && header[10] == 'B' && header[11] == 'P',
            _ => false
        };
    }
}
