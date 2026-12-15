using MODELZONE.Application.DTOs;

namespace MODELZONE.Application.Interfaces.Services;

public interface ICouponService
{
    Task<IEnumerable<CouponDto>> GetAllCouponsAsync();
    Task<CouponDto> CreateCouponAsync(CreateCouponDto dto);
    Task SetCouponActiveAsync(int id, UpdateCouponDto dto);
    Task DeleteCouponAsync(int id);
}
