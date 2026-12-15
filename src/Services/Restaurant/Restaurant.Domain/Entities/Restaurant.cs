
using Restaurant.Domain.Common;
using Restaurant.Domain.Exceptions;
using Restaurant.Domain.ValueObjects;

namespace Restaurant.Domain.Entities;

public sealed class Restaurant : BaseEntity
{
    private readonly List<WorkingPeriod> _workingPeriods = [];
    private readonly List<MenuCategory> _menuCategories = [];
    private readonly List<DeliveryArea> _deliveryAreas = [];
    private readonly List<DeliverySlot> _deliverySlots = [];

    public string Name { get; private set; } = string.Empty;

    public string? Description { get; private set; }

    public RestaurantAddress Address { get; private set; } = null!;

    public string PhoneNumber { get; private set; } = string.Empty;

    public bool IsActive { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    public DeliverySettings DeliverySettings { get; private set; } = null!;

    public IReadOnlyCollection<WorkingPeriod> WorkingPeriods =>
        _workingPeriods.AsReadOnly();

    public IReadOnlyCollection<MenuCategory> MenuCategories =>
        _menuCategories.AsReadOnly();

    public IReadOnlyCollection<DeliveryArea> DeliveryAreas =>
        _deliveryAreas.AsReadOnly();

    public IReadOnlyCollection<DeliverySlot> DeliverySlots =>
        _deliverySlots.AsReadOnly();

    private Restaurant()
    {
    }

    public Restaurant(
        string name,
        RestaurantAddress address,
        string? description,
        string phoneNumber)
    {
        Name = ValidateName(name);
        Description = ValidateDescription(description);
        Address = address ?? throw new ArgumentNullException(nameof(address));
        PhoneNumber = ValidatePhoneNumber(phoneNumber);

        DeliverySettings = new DeliverySettings(0);

        IsActive = true;
        CreatedAtUtc = DateTime.UtcNow;
    }

    public void UpdateInfo(
        string name,
        string? description,
        string phoneNumber)
    {
        var validatedName = ValidateName(name);
        var validatedDescription = ValidateDescription(description);
        var validatedPhoneNumber = ValidatePhoneNumber(phoneNumber);

        Name = validatedName;
        Description = validatedDescription;
        PhoneNumber = validatedPhoneNumber;
    }

    public void UpdateAddress(RestaurantAddress address)
    {
        Address = address ?? throw new ArgumentNullException(nameof(address));
    }

    public void UpdateDeliverySettings(DeliverySettings deliverySettings)
    {
        DeliverySettings = deliverySettings ??
            throw new ArgumentNullException(nameof(deliverySettings));
    }

    public void UpdateWorkingPeriods(
        IEnumerable<WorkingPeriod> workingPeriods)
    {
        ArgumentNullException.ThrowIfNull(workingPeriods);

        var periods = workingPeriods.ToList();

        if (periods.Any(period => period is null))
        {
            throw new DomainException(
                "Working periods cannot contain null values.");
        }

        foreach (var dayGroup in periods.GroupBy(
                     period => period.DayOfWeek))
        {
            var orderedPeriods = dayGroup
                .OrderBy(period => period.OpenTime)
                .ToList();

            for (var i = 1; i < orderedPeriods.Count; i++)
            {
                if (orderedPeriods[i].OpenTime <
                    orderedPeriods[i - 1].CloseTime)
                {
                    throw new DomainException(
                        $"Working periods cannot overlap on {dayGroup.Key}.");
                }
            }
        }

        _workingPeriods.Clear();
        _workingPeriods.AddRange(periods);
    }

    public void AddDeliveryArea(DeliveryArea deliveryArea)
    {
        ArgumentNullException.ThrowIfNull(deliveryArea);

        if (deliveryArea.RestaurantId != Id)
        {
            throw new DomainException(
                "Delivery area belongs to a different restaurant.");
        }

        if (_deliveryAreas.Any(existing =>
                string.Equals(
                    existing.Province,
                    deliveryArea.Province,
                    StringComparison.OrdinalIgnoreCase) &&
                string.Equals(
                    existing.City,
                    deliveryArea.City,
                    StringComparison.OrdinalIgnoreCase)))
        {
            throw new DomainException(
                "A delivery area for this city already exists.");
        }

        _deliveryAreas.Add(deliveryArea);
    }

    public void RemoveDeliveryArea(Guid deliveryAreaId)
    {
        var deliveryArea = _deliveryAreas.FirstOrDefault(
            area => area.Id == deliveryAreaId);

        if (deliveryArea is null)
        {
            throw new DomainException("Delivery area was not found.");
        }

        _deliveryAreas.Remove(deliveryArea);
    }

    public void AddDeliverySlot(DeliverySlot deliverySlot)
    {
        ArgumentNullException.ThrowIfNull(deliverySlot);

        if (deliverySlot.RestaurantId != Id)
        {
            throw new DomainException(
                "Delivery slot belongs to a different restaurant.");
        }

        var hasOverlap = _deliverySlots.Any(existing =>
            deliverySlot.StartTimeUtc < existing.EndTimeUtc &&
            deliverySlot.EndTimeUtc > existing.StartTimeUtc);

        if (hasOverlap)
        {
            throw new DomainException(
                "Delivery slots cannot overlap.");
        }

        _deliverySlots.Add(deliverySlot);
    }

    public void RemoveDeliverySlot(Guid deliverySlotId)
    {
        var deliverySlot = _deliverySlots.FirstOrDefault(
            slot => slot.Id == deliverySlotId);

        if (deliverySlot is null)
        {
            throw new DomainException(
                "Delivery slot was not found.");
        }

        if (deliverySlot.ReservedOrders > 0)
        {
            throw new DomainException(
                "A delivery slot with reservations cannot be removed.");
        }

        _deliverySlots.Remove(deliverySlot);
    }

    public void Activate()
    {
        IsActive = true;
    }

    public void Deactivate()
    {
        IsActive = false;
    }

    private static string ValidateName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Restaurant name is required.");

        name = name.Trim();

        if (name.Length > 150)
            throw new DomainException(
                "Restaurant name cannot exceed 150 characters.");

        return name;
    }

    private static string? ValidateDescription(string? description)
    {
        description = description?.Trim();

        if (description?.Length > 1000)
            throw new DomainException(
                "Restaurant description cannot exceed 1000 characters.");

        return string.IsNullOrEmpty(description)
            ? null
            : description;
    }

    private static string ValidatePhoneNumber(string phoneNumber)
    {
        if (string.IsNullOrWhiteSpace(phoneNumber))
            throw new DomainException("Restaurant phone number is required.");

        phoneNumber = phoneNumber.Trim();

        if (phoneNumber.Length > 30)
            throw new DomainException(
                "Restaurant phone number cannot exceed 30 characters.");

        return phoneNumber;
    }

    public void AddMenuCategory(MenuCategory category)
    {
        ArgumentNullException.ThrowIfNull(category);

        if (category.RestaurantId != Id)
            throw new DomainException(
                "Menu category belongs to a different restaurant.");

        if (_menuCategories.Any(existing =>
            string.Equals(
                existing.Name,
                category.Name,
                StringComparison.OrdinalIgnoreCase)))
        {
            throw new DomainException(
                "A menu category with this name already exists.");
        }

        _menuCategories.Add(category);
    }

    public void RemoveMenuCategory(Guid categoryId)
    {
        var category = _menuCategories.FirstOrDefault(
            item => item.Id == categoryId);

        if (category is null)
            throw new DomainException("Menu category was not found.");

        _menuCategories.Remove(category);
    }
}
