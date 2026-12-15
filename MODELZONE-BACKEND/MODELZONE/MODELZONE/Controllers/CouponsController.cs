using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MODELZONE.Application.DTOs;
using MODELZONE.Application.Interfaces.Services;

namespace MODELZONE.API.Controllers;

// A kuponokat csak az admin kezeli. A vásárló a pénztárban a kuponkódot
// a rendeléssel együtt adja meg (lásd: OrdersController - quote, CreateOrder).
[Route("api/[controller]")]
[ApiController]
[Authorize(Roles = "Admin")]
public class CouponsController : ControllerBase
{
    private readonly ICouponService _couponService;

    public CouponsController(ICouponService couponService)
    {
        _couponService = couponService;
    }

    // GET: api/coupons
    [HttpGet]
    public async Task<ActionResult<IEnumerable<CouponDto>>> GetAllCoupons()
    {
        var coupons = await _couponService.GetAllCouponsAsync();
        return Ok(coupons);
    }

    // POST: api/coupons
    [HttpPost]
    public async Task<IActionResult> CreateCoupon(CreateCouponDto dto)
    {
        try
        {
            var coupon = await _couponService.CreateCouponAsync(dto);

            return Created($"api/coupons/{coupon.Id}", coupon);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    // PUT: api/coupons/5 - aktiválás / kikapcsolás
    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateCoupon(int id, UpdateCouponDto dto)
    {
        try
        {
            await _couponService.SetCouponActiveAsync(id, dto);
            return NoContent();
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
    }

    // DELETE: api/coupons/5
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteCoupon(int id)
    {
        try
        {
            await _couponService.DeleteCouponAsync(id);
            return NoContent();
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
    }
}
