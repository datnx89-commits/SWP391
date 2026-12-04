using System.Text.RegularExpressions;
using ASM_System.Application.DTOs.Admin.Settings;
using ASM_System.Application.DTOs.Common;
using ASM_System.Application.Interfaces.IRepositories;
using ASM_System.Application.Interfaces.IServices;
using ASM_System.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ASM_System.Infrastructure.Implement.Services;

public partial class AdminSettingService(IAdminSettingRepository settingRepository) : IAdminSettingService
{
    private const int DefaultPage = 1;
    private const int DefaultPageSize = 10;
    private const int MaxPageSize = 50;
    private const int MaxKeyLength = 100;
    private const int MaxValueLength = 500;
    private const int MaxDescriptionLength = 1000;

    private const string RoleType = "ROLE";
    private const string SubjectType = "SUBJECT";
    private const string SemesterType = "SEMESTER";

    private const string RolePrefix = "ROLE_";
    private const string SubjectPrefix = "SUBJECT_";
    private const string SemesterPrefix = "SEMESTER_";

    [GeneratedRegex("^[A-Za-z0-9_]+$")]
    private static partial Regex SettingCodeRegex();

    public async Task<ApiResponse<PagedResult<AdminSettingListItemDto>>> GetSettingsAsync(
        AdminSettingFilterDto filter,
        CancellationToken cancellationToken = default)
    {
        filter ??= new AdminSettingFilterDto();

        var page = filter.Page < 1 ? DefaultPage : filter.Page;
        var pageSize = filter.PageSize is < 1 or > MaxPageSize ? DefaultPageSize : filter.PageSize;

        string? typePrefix = null;
        if (!string.IsNullOrWhiteSpace(filter.Type) &&
            !string.Equals(filter.Type.Trim(), "ALL", StringComparison.OrdinalIgnoreCase))
        {
            var normalizedType = NormalizeType(filter.Type);
            if (normalizedType is null)
            {
                return ApiResponse<PagedResult<AdminSettingListItemDto>>.Fail(
                    400,
                    "MSG-SETTING-01",
                    "Setting type is required or invalid.");
            }

            typePrefix = ToPrefix(normalizedType);
        }

        bool? isActive = null;
        if (!string.IsNullOrWhiteSpace(filter.Status) &&
            !string.Equals(filter.Status.Trim(), "ALL", StringComparison.OrdinalIgnoreCase))
        {
            if (string.Equals(filter.Status.Trim(), "ACTIVE", StringComparison.OrdinalIgnoreCase))
            {
                isActive = true;
            }
            else if (string.Equals(filter.Status.Trim(), "INACTIVE", StringComparison.OrdinalIgnoreCase))
            {
                isActive = false;
            }
            else
            {
                return ApiResponse<PagedResult<AdminSettingListItemDto>>.Fail(
                    400,
                    "MSG-SETTING-18",
                    "Setting status is invalid.");
            }
        }

        var keyword = string.IsNullOrWhiteSpace(filter.Keyword) ? null : filter.Keyword.Trim();

        var (items, totalCount) = await settingRepository.GetPagedAsync(
            typePrefix,
            isActive,
            keyword,
            page,
            pageSize,
            cancellationToken);

        var totalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize);

        var paged = new PagedResult<AdminSettingListItemDto>
        {
            Items = items.Select(MapToListItem).ToList(),
            Pagination = new PaginationInfo
            {
                Page = page,
                PageSize = pageSize,
                TotalItems = totalCount,
                TotalPages = totalPages
            }
        };

        if (totalCount == 0)
        {
            return ApiResponse<PagedResult<AdminSettingListItemDto>>.Ok(
                paged,
                "MSG-SETTING-22",
                "No settings found.");
        }

        return ApiResponse<PagedResult<AdminSettingListItemDto>>.Ok(
            paged,
            "MSG-SETTING-00",
            "Setting list retrieved successfully.");
    }

    public async Task<ApiResponse<AdminSettingDetailDto>> GetSettingDetailAsync(
        long settingId,
        CancellationToken cancellationToken = default)
    {
        if (settingId <= 0)
        {
            return ApiResponse<AdminSettingDetailDto>.Fail(404, "MSG-SETTING-15", "Setting does not exist.");
        }

        var entity = await settingRepository.GetByIdAsync(settingId, trackChanges: false, cancellationToken);
        if (entity is null || !IsManagedSettingKey(entity.SettingKey))
        {
            return ApiResponse<AdminSettingDetailDto>.Fail(404, "MSG-SETTING-15", "Setting does not exist.");
        }

        return ApiResponse<AdminSettingDetailDto>.Ok(
            MapToDetail(entity),
            "MSG-SETTING-00",
            "Setting detail retrieved successfully.");
    }

    public async Task<ApiResponse<AdminSettingDetailDto>> CreateSettingAsync(
        CreateSettingRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.Type))
        {
            return ApiResponse<AdminSettingDetailDto>.Fail(400, "MSG-SETTING-09", "Setting type is required.");
        }

        var normalizedType = NormalizeType(request.Type);
        if (normalizedType is null)
        {
            return ApiResponse<AdminSettingDetailDto>.Fail(400, "MSG-SETTING-01", "Setting type is required or invalid.");
        }

        if (normalizedType == RoleType)
        {
            return ApiResponse<AdminSettingDetailDto>.Fail(400, "MSG-SETTING-02", "Only subjects and semesters can be created.");
        }

        var rawCode = request.SettingCode?.Trim() ?? string.Empty;
        if (string.IsNullOrEmpty(rawCode))
        {
            return ApiResponse<AdminSettingDetailDto>.Fail(400, "MSG-SETTING-10", "Setting code is required.");
        }

        if (!SettingCodeRegex().IsMatch(rawCode))
        {
            return ApiResponse<AdminSettingDetailDto>.Fail(
                400,
                "MSG-SETTING-03",
                "Setting code must contain only letters, numbers, and underscores.");
        }

        var settingValue = request.SettingValue?.Trim() ?? string.Empty;
        if (string.IsNullOrEmpty(settingValue))
        {
            return ApiResponse<AdminSettingDetailDto>.Fail(400, "MSG-SETTING-11", "Setting value is required.");
        }

        if (settingValue.Length > MaxValueLength)
        {
            return ApiResponse<AdminSettingDetailDto>.Fail(
                400,
                "MSG-SETTING-04",
                $"Setting value must not exceed {MaxValueLength} characters.");
        }

        var description = request.Description?.Trim() ?? string.Empty;
        if (description.Length > MaxDescriptionLength)
        {
            return ApiResponse<AdminSettingDetailDto>.Fail(
                400,
                "MSG-SETTING-14",
                $"Setting description must not exceed {MaxDescriptionLength} characters.");
        }

        var prefix = ToPrefix(normalizedType);
        var generatedKey = $"{prefix}{rawCode.ToUpperInvariant()}";

        if (generatedKey.Length > MaxKeyLength)
        {
            return ApiResponse<AdminSettingDetailDto>.Fail(
                400,
                "MSG-SETTING-12",
                "Setting key must not exceed 100 characters.");
        }

        if (await settingRepository.ExistsByKeyAsync(generatedKey, excludeSettingId: null, cancellationToken))
        {
            return ApiResponse<AdminSettingDetailDto>.Fail(
                409,
                "MSG-SETTING-05",
                "Setting key already exists.");
        }

        var now = DateTime.UtcNow;
        var entity = new Setting
        {
            SettingKey = generatedKey,
            SettingValue = settingValue,
            ValueType = "STRING",
            Description = description,
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now
        };

        try
        {
            var created = await settingRepository.AddAsync(entity, cancellationToken);
            return ApiResponse<AdminSettingDetailDto>.Ok(
                MapToDetail(created),
                "MSG-SETTING-06",
                "Setting created successfully.",
                statusCode: 201);
        }
        catch (DbUpdateException)
        {
            if (await settingRepository.ExistsByKeyAsync(generatedKey, excludeSettingId: null, cancellationToken))
            {
                return ApiResponse<AdminSettingDetailDto>.Fail(409, "MSG-SETTING-05", "Setting key already exists.");
            }

            return ApiResponse<AdminSettingDetailDto>.Fail(400, "MSG-SETTING-14", "Unable to create setting.");
        }
    }

    public async Task<ApiResponse<AdminSettingDetailDto>> UpdateSettingAsync(
        long settingId,
        UpdateSettingRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (settingId <= 0)
        {
            return ApiResponse<AdminSettingDetailDto>.Fail(404, "MSG-SETTING-15", "Setting does not exist.");
        }

        var entity = await settingRepository.GetByIdAsync(settingId, trackChanges: true, cancellationToken);
        if (entity is null || !IsManagedSettingKey(entity.SettingKey))
        {
            return ApiResponse<AdminSettingDetailDto>.Fail(404, "MSG-SETTING-15", "Setting does not exist.");
        }

        if (request is null || string.IsNullOrWhiteSpace(request.Type))
        {
            return ApiResponse<AdminSettingDetailDto>.Fail(400, "MSG-SETTING-16", "Setting type is invalid.");
        }

        var normalizedType = NormalizeType(request.Type);
        if (normalizedType is null)
        {
            return ApiResponse<AdminSettingDetailDto>.Fail(400, "MSG-SETTING-16", "Setting type is invalid.");
        }

        var settingValue = request.SettingValue?.Trim() ?? string.Empty;
        if (string.IsNullOrEmpty(settingValue))
        {
            return ApiResponse<AdminSettingDetailDto>.Fail(400, "MSG-SETTING-17", "Setting name is required.");
        }

        if (settingValue.Length > MaxValueLength)
        {
            return ApiResponse<AdminSettingDetailDto>.Fail(
                400,
                "MSG-SETTING-04",
                $"Setting value must not exceed {MaxValueLength} characters.");
        }

        if (!request.IsActive.HasValue)
        {
            return ApiResponse<AdminSettingDetailDto>.Fail(400, "MSG-SETTING-18", "Setting status is invalid.");
        }

        var description = request.Description?.Trim() ?? string.Empty;
        if (description.Length > MaxDescriptionLength)
        {
            return ApiResponse<AdminSettingDetailDto>.Fail(
                400,
                "MSG-SETTING-20",
                $"Setting description must not exceed {MaxDescriptionLength} characters.");
        }

        var codePart = ExtractCodePart(entity.SettingKey);
        if (string.IsNullOrWhiteSpace(codePart) || !SettingCodeRegex().IsMatch(codePart))
        {
            return ApiResponse<AdminSettingDetailDto>.Fail(400, "MSG-SETTING-19", "Setting code is invalid.");
        }

        var updatedKey = $"{ToPrefix(normalizedType)}{codePart.ToUpperInvariant()}";
        if (updatedKey.Length > MaxKeyLength)
        {
            return ApiResponse<AdminSettingDetailDto>.Fail(
                400,
                "MSG-SETTING-12",
                "Setting key must not exceed 100 characters.");
        }

        if (await settingRepository.ExistsByKeyAsync(updatedKey, excludeSettingId: settingId, cancellationToken))
        {
            return ApiResponse<AdminSettingDetailDto>.Fail(
                409,
                "MSG-SETTING-13",
                "Setting key already exists.");
        }

        entity.SettingKey = updatedKey;
        entity.SettingValue = settingValue;
        entity.Description = description;
        entity.IsActive = request.IsActive.Value;
        entity.UpdatedAt = DateTime.UtcNow;

        try
        {
            await settingRepository.UpdateAsync(entity, cancellationToken);
            return ApiResponse<AdminSettingDetailDto>.Ok(
                MapToDetail(entity),
                "MSG-SETTING-07",
                "Setting updated successfully.");
        }
        catch (DbUpdateException)
        {
            if (await settingRepository.ExistsByKeyAsync(updatedKey, excludeSettingId: settingId, cancellationToken))
            {
                return ApiResponse<AdminSettingDetailDto>.Fail(409, "MSG-SETTING-13", "Setting key already exists.");
            }

            return ApiResponse<AdminSettingDetailDto>.Fail(400, "MSG-SETTING-20", "Unable to update setting.");
        }
    }

    public async Task<ApiResponse<AdminSettingDetailDto>> ChangeSettingStatusAsync(
        long settingId,
        UpdateSettingStatusRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (settingId <= 0)
        {
            return ApiResponse<AdminSettingDetailDto>.Fail(404, "MSG-SETTING-15", "Setting does not exist.");
        }

        var entity = await settingRepository.GetByIdAsync(settingId, trackChanges: true, cancellationToken);
        if (entity is null || !IsManagedSettingKey(entity.SettingKey))
        {
            return ApiResponse<AdminSettingDetailDto>.Fail(404, "MSG-SETTING-15", "Setting does not exist.");
        }

        if (request is null || !request.IsActive.HasValue)
        {
            return ApiResponse<AdminSettingDetailDto>.Fail(400, "MSG-SETTING-18", "Setting status is invalid.");
        }

        entity.IsActive = request.IsActive.Value;
        entity.UpdatedAt = DateTime.UtcNow;

        try
        {
            await settingRepository.UpdateAsync(entity, cancellationToken);
            return ApiResponse<AdminSettingDetailDto>.Ok(
                MapToDetail(entity),
                "MSG-SETTING-08",
                "Setting status updated successfully.");
        }
        catch (DbUpdateException)
        {
            return ApiResponse<AdminSettingDetailDto>.Fail(400, "MSG-SETTING-21", "Unable to update setting status.");
        }
    }

    private static bool IsManagedSettingKey(string? settingKey)
    {
        if (string.IsNullOrWhiteSpace(settingKey))
        {
            return false;
        }

        return settingKey.StartsWith(RolePrefix, StringComparison.OrdinalIgnoreCase)
            || settingKey.StartsWith(SubjectPrefix, StringComparison.OrdinalIgnoreCase)
            || settingKey.StartsWith(SemesterPrefix, StringComparison.OrdinalIgnoreCase);
    }

    private static string? NormalizeType(string? rawType)
    {
        if (string.IsNullOrWhiteSpace(rawType))
        {
            return null;
        }

        var normalized = rawType.Trim().ToUpperInvariant().Replace(" ", "_");
        return normalized switch
        {
            "ROLE" or "USER_ROLE" or "ROLE_" => RoleType,
            "SUBJECT" or "SUBJECT_" => SubjectType,
            "SEMESTER" or "SEMESTER_" => SemesterType,
            _ => null
        };
    }

    private static string ToPrefix(string typeCode) => typeCode switch
    {
        RoleType => RolePrefix,
        SubjectType => SubjectPrefix,
        SemesterType => SemesterPrefix,
        _ => throw new ArgumentOutOfRangeException(nameof(typeCode))
    };

    private static string ResolveTypeCode(string settingKey)
    {
        if (settingKey.StartsWith(RolePrefix, StringComparison.OrdinalIgnoreCase))
        {
            return RoleType;
        }

        if (settingKey.StartsWith(SubjectPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return SubjectType;
        }

        if (settingKey.StartsWith(SemesterPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return SemesterType;
        }

        return string.Empty;
    }

    private static string ResolveTypeLabel(string typeCode) => typeCode switch
    {
        RoleType => "User Role",
        SubjectType => "Subject",
        SemesterType => "Semester",
        _ => "Unknown"
    };

    private static string ExtractCodePart(string settingKey)
    {
        if (settingKey.StartsWith(RolePrefix, StringComparison.OrdinalIgnoreCase))
        {
            return settingKey[RolePrefix.Length..];
        }

        if (settingKey.StartsWith(SubjectPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return settingKey[SubjectPrefix.Length..];
        }

        if (settingKey.StartsWith(SemesterPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return settingKey[SemesterPrefix.Length..];
        }

        var idx = settingKey.IndexOf('_');
        return idx >= 0 && idx + 1 < settingKey.Length ? settingKey[(idx + 1)..] : settingKey;
    }

    private static AdminSettingListItemDto MapToListItem(Setting entity)
    {
        var typeCode = ResolveTypeCode(entity.SettingKey);
        return new AdminSettingListItemDto
        {
            SettingId = entity.SettingId,
            SettingKey = entity.SettingKey,
            SettingValue = entity.SettingValue,
            TypeCode = typeCode,
            TypeLabel = ResolveTypeLabel(typeCode),
            ValueType = entity.ValueType,
            Description = entity.Description,
            IsActive = entity.IsActive,
            CreatedAt = entity.CreatedAt,
            UpdatedAt = entity.UpdatedAt
        };
    }

    private static AdminSettingDetailDto MapToDetail(Setting entity)
    {
        var typeCode = ResolveTypeCode(entity.SettingKey);
        return new AdminSettingDetailDto
        {
            SettingId = entity.SettingId,
            SettingKey = entity.SettingKey,
            SettingCode = ExtractCodePart(entity.SettingKey),
            SettingValue = entity.SettingValue,
            TypeCode = typeCode,
            TypeLabel = ResolveTypeLabel(typeCode),
            ValueType = entity.ValueType,
            Description = entity.Description,
            IsActive = entity.IsActive,
            CreatedAt = entity.CreatedAt,
            UpdatedAt = entity.UpdatedAt
        };
    }
}
