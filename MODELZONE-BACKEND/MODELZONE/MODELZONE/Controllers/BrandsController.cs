
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MODELZONE.Application.DTOs;
using MODELZONE.Application.Interfaces.Services;

namespace MODELZONE.API.Controllers;

[Route("api/[controller]")]
[ApiController]
public class BrandsController : ControllerBase
{
    private readonly IBrandService _brandService;

    public BrandsController(IBrandService brandService)
    {
        _brandService = brandService;
    }

    // GET: api/brands
    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<IEnumerable<BrandDto>>> GetAllBrands()
    {
        var brands = await _brandService.GetAllBrandsAsync();
        return Ok(brands);
    }

    // GET: api/brands/5
    [HttpGet("{id}")]
    [AllowAnonymous]
    public async Task<ActionResult<BrandDto>> GetBrandById(int id)
    {
        var brand = await _brandService.GetBrandByIdAsync(id);

        if (brand == null)
            return NotFound();

        return Ok(brand);
    }

    // POST: api/brands
    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<BrandDto>> CreateBrand(BrandDto brandDto)
    {
        var brand = await _brandService.CreateBrandAsync(brandDto);

        return CreatedAtAction(
            nameof(GetBrandById),
            new { id = brand.Id },
            brand
        );
    }

    // PUT: api/brands/5
    [HttpPut("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateBrand(int id, BrandDto brandDto)
    {
        if (id != brandDto.Id)
            return BadRequest(new { message = "The brand ID does not match." });

        try
        {
            await _brandService.UpdateBrandAsync(id, brandDto);
            return NoContent();
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
    }

    // DELETE: api/brands/5
    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteBrand(int id)
    {
        try
        {
            await _brandService.DeleteBrandAsync(id);
            return NoContent();
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        catch (DbUpdateException)
        {
            return Conflict(new
            {
                message = "A márka nem törölhető, mert vannak hozzá tartozó termékek."
            });
        }
    }
}
