
namespace SkillForge.Api.Models.DTOs.Common;

public sealed class PaginationQueryDto
{
    public int PageNumber { get; set; } = 1;

    public int PageSize { get; set; } = 10;

    // Prevent excessively large database queries.
    public const int MaximumPageSize = 100;

    public void Normalize()
    {
        if (PageNumber < 1)
        {
            PageNumber = 1;
        }

        if (PageSize < 1)
        {
            PageSize = 10;
        }

        if (PageSize > MaximumPageSize)
        {
            PageSize = MaximumPageSize;
        }
    }

    public int GetSkip()
    {
        return (PageNumber - 1) * PageSize;
    }
}
