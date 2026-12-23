using System.Text.Json;
using CarStop.Application.Common.Models;
using CarStop.Domain.Common;
using CarStop.Domain.Entities;
using CarStop.Domain.Enums;
using Xunit;

namespace CarStop.Tests.Foundation;

public sealed class DomainInvariantsAndWireTests
{
    [Fact]
    public void ParkingLotStatus_Pending_ShouldPreserveLegacyPedingWireValue()
    {
        Assert.Equal("peding", ParkingLotStatus.Pending.ToWireValue());
        Assert.Equal(ParkingLotStatus.Pending, ParkingLotStatusExtensions.ParseWireValue("peding"));
        Assert.Equal(ParkingLotStatus.Pending, ParkingLotStatusExtensions.ParseWireValue("pending"));
    }

    [Fact]
    public void RecordParking_ProgressiveBarrierFlow_ShouldEnforcePlateBeforeExit()
    {
        var entry = new DateTime(2026, 5, 10, 12, 0, 0, DateTimeKind.Utc);
        var record = new RecordParking
        {
            ParkingLotId = 1,
            Carplate = null,
            EntryTime = entry,
            IsActive = true
        };

        // Cannot exit without plate attached
        Assert.Throws<DomainValidationException>(() => record.CompleteExit(entry.AddMinutes(45)));

        // Attach plate progressively
        record.AttachCarplate("abc-1d23");
        Assert.Equal("ABC1D23", record.Carplate);

        var (minutes, hours) = record.CompleteExit(entry.AddMinutes(90), paymentId: 42);
        Assert.False(record.IsActive);
        Assert.Equal(90, minutes);
        Assert.Equal(1.50m, hours);
        Assert.Equal(42, record.PaymentId);

        // Cannot re-attach plate after exit
        Assert.Throws<ConflictDomainException>(() => record.AttachCarplate("XYZ9999"));
    }

    [Fact]
    public void UserVoucher_DeductMinutes_ShouldTrackUsageAndExpiration()
    {
        var now = new DateTime(2026, 6, 1, 10, 0, 0, DateTimeKind.Utc);
        var voucher = new UserVoucher
        {
            UserId = 10,
            CampaignId = 1,
            MinutesGranted = 60,
            MinutesUsed = 0,
            ExpiresAt = now.AddDays(5)
        };

        var firstApplied = voucher.DeductMinutes(40, now);
        Assert.Equal(40, firstApplied);
        Assert.Equal(20, voucher.RemainingMinutes);
        Assert.Equal(UserVoucher.StatusActive, voucher.Status);

        var secondApplied = voucher.DeductMinutes(30, now);
        Assert.Equal(20, secondApplied);
        Assert.Equal(0, voucher.RemainingMinutes);
        Assert.Equal(UserVoucher.StatusUsed, voucher.Status);

        Assert.Throws<DomainValidationException>(() => voucher.DeductMinutes(10, now));
    }

    [Fact]
    public void Journey_StateMachine_ShouldTransitionCleanlyAndRejectMutationsAfterCompletion()
    {
        var t0 = new DateTime(2026, 6, 1, 14, 0, 0, DateTimeKind.Utc);
        var journey = new Journey
        {
            AppUserId = 5,
            ParkingLotId = 3,
            Status = JourneyStatus.ROUTING,
            StartedAt = t0
        };

        journey.MarkSignalLost(t0.AddMinutes(2));
        Assert.Equal(JourneyStatus.SIGNAL_LOST, journey.Status);

        journey.RecordPing(-23.5505200m, -46.6333080m, 30m, t0.AddMinutes(3), enteredGeofence: true);
        Assert.Equal(JourneyStatus.ARRIVED, journey.Status);
        Assert.True(journey.IsArrivedGeofence);

        journey.ApplyConfirmation(JourneyConfirmationAction.CONFIRM_PARKED, null, t0.AddMinutes(4));
        Assert.Equal(JourneyStatus.PARKED, journey.Status);

        journey.ApplyConfirmation(JourneyConfirmationAction.CONFIRM_PAYMENT, paymentId: 77, t0.AddMinutes(30));
        Assert.Equal(JourneyStatus.COMPLETED, journey.Status);
        Assert.Equal(77, journey.PaymentId);

        Assert.Throws<ConflictDomainException>(() =>
            journey.RecordPing(-23.55m, -46.63m, 0m, t0.AddMinutes(31)));
    }

    [Fact]
    public void PaginationEnvelopes_ShouldSerializeToExactLegacyWireShapes()
    {
        var standardPaged = PagedResponse<string>.Create(["lot-a", "lot-b"], page: 1, limit: 2, total: 5);
        using var standardDoc = JsonDocument.Parse(JsonSerializer.Serialize(standardPaged));
        Assert.Equal(1, standardDoc.RootElement.GetProperty("page").GetInt32());
        Assert.Equal(2, standardDoc.RootElement.GetProperty("limit").GetInt32());
        Assert.Equal(5, standardDoc.RootElement.GetProperty("total").GetInt32());
        Assert.Equal(3, standardDoc.RootElement.GetProperty("totalPages").GetInt32());
        Assert.Equal(2, standardDoc.RootElement.GetProperty("data").GetArrayLength());

        var recordsPaged = RecordsPagedResponse<int>.Create([101, 102], page: 2, pageSize: 10, total: 25);
        using var recordsDoc = JsonDocument.Parse(JsonSerializer.Serialize(recordsPaged));
        var pagination = recordsDoc.RootElement.GetProperty("pagination");
        Assert.Equal(2, pagination.GetProperty("page").GetInt32());
        Assert.Equal(10, pagination.GetProperty("pageSize").GetInt32());
        Assert.Equal(25, pagination.GetProperty("total").GetInt32());
        Assert.Equal(3, pagination.GetProperty("totalPages").GetInt32());
        Assert.Equal(2, recordsDoc.RootElement.GetProperty("data").GetArrayLength());
    }
}
