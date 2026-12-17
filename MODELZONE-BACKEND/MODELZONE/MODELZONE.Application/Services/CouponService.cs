using MODELZONE.Application.DTOs;
using MODELZONE.Application.Interfaces.Repositories;
using MODELZONE.Application.Interfaces.Services;
using MODELZONE.Domain.Entities;

namespace MODELZONE.Application.Services;

public class CouponService : ICouponService
{
    private readonly ICouponRepository _couponRepository;

    public CouponService(ICouponRepository couponRepository)
    {
        _couponRepository = couponRepository;
    }

    public async Task<IEnumerable<CouponDto>> GetAllCouponsAsync()
    {
        var coupons = await _couponRepository.GetAllAsync();

        return coupons
            .OrderByDescending(c => c.CreatedAt)
            .Select(MapToDto)
            .ToList();
    }

    public async Task<CouponDto> CreateCouponAsync(CreateCouponDto dto)
    {
        var code = dto.Code.Trim().ToUpperInvariant();
        var type = dto.Type.Trim().ToLowerInvariant();

        if (type != Coupon.TypePercent && type != Coupon.TypeFixed)
        {
            throw new InvalidOperationException(
                "A kupon típusa csak \"percent\" vagy \"fixed\" lehet.");
        }

        if (type == Coupon.TypePercent && dto.Value > 100)
        {
            throw new InvalidOperationException(
                "A százalékos kedvezmény legfeljebb 100 lehet.");
        }

        if (await _couponRepository.GetByCodeAsync(code) != null)
        {
            throw new InvalidOperationException("Ez a kuponkód már létezik.");
        }

        var coupon = new Coupon
        {
            Code = code,
            Type = type,
            Value = dto.Value,
            IsActive = true,
            UsedCount = 0,
            CreatedAt = DateTime.UtcNow
        };

        await _couponRepository.AddAsync(coupon);

        return MapToDto(coupon);
    }

    public async Task SetCouponActiveAsync(int id, UpdateCouponDto dto)
    {
        var coupon = await _couponRepository.GetByIdAsync(id);

        if (coupon == null)
        {
            throw new KeyNotFoundException(
                $"Coupon with ID {id} was not found.");
        }

        coupon.IsActive = dto.IsActive;

        _couponRepository.Update(coupon);
    }

    public async Task DeleteCouponAsync(int id)
    {
        var coupon = await _couponRepository.GetByIdAsync(id);

        if (coupon == null)
        {
            throw new KeyNotFoundException(
                $"Coupon with ID {id} was not found.");
        }

        _couponRepository.Delete(coupon);
    }

    private static CouponDto MapToDto(Coupon coupon)
    {
        return new CouponDto
        {
            Id = coupon.Id,
            Code = coupon.Code,
            Type = coupon.Type,
            Value = coupon.Value,
            IsActive = coupon.IsActive,
            UsedCount = coupon.UsedCount,
            CreatedAt = DateTime.SpecifyKind(coupon.CreatedAt, DateTimeKind.Utc)
        };
    }
}
