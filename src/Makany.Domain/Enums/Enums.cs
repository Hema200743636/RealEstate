using System.ComponentModel.DataAnnotations;

namespace Makany.Domain.Enums;

public enum UnitStatus
{
    [Display(Name = "Available")] Available = 0,
    [Display(Name = "Reserved")] Reserved = 1,
    [Display(Name = "Sold")] Sold = 2
}

public enum UnitType
{
    [Display(Name = "Apartment")] Apartment = 0,
    [Display(Name = "Villa")] Villa = 1,
    [Display(Name = "Townhouse")] Townhouse = 2,
    [Display(Name = "Duplex")] Duplex = 3,
    [Display(Name = "Studio")] Studio = 4,
    [Display(Name = "Office")] Office = 5,
    [Display(Name = "Shop")] Shop = 6
}

public enum FinishingType
{
    [Display(Name = "Fully Finished")] Finished = 0,
    [Display(Name = "Semi Finished")] SemiFinished = 1,
    [Display(Name = "Core & Shell")] CoreAndShell = 2
}

public enum InstallmentFrequency
{
    [Display(Name = "Monthly")] Monthly = 0,
    [Display(Name = "Quarterly")] Quarterly = 1,
    [Display(Name = "Yearly")] Yearly = 2
}

public enum MediaType
{
    [Display(Name = "Image")] Image = 0,
    [Display(Name = "Video")] Video = 1,
    [Display(Name = "Floor Plan")] FloorPlan = 2,
    [Display(Name = "360° Tour")] Tour360 = 3
}

public enum LeadStatus
{
    [Display(Name = "New")] New = 0,
    [Display(Name = "Contacted")] Contacted = 1,
    [Display(Name = "Visit Scheduled")] VisitScheduled = 2,
    [Display(Name = "Negotiation")] Negotiation = 3,
    [Display(Name = "Won")] Won = 4,
    [Display(Name = "Lost")] Lost = 5
}

public enum LeadSource
{
    [Display(Name = "Website")] Website = 0,
    [Display(Name = "Walk-in")] WalkIn = 1,
    [Display(Name = "Phone call")] Phone = 2,
    [Display(Name = "Referral")] Referral = 3,
    [Display(Name = "Social media")] SocialMedia = 4,
    [Display(Name = "Other")] Other = 5
}

public enum LeadActivityType
{
    [Display(Name = "Created")] Created = 0,
    [Display(Name = "Status changed")] StatusChanged = 1,
    [Display(Name = "Assigned")] Assigned = 2,
    [Display(Name = "Follow-up")] FollowUp = 3,
    [Display(Name = "Visit")] Visit = 4,
    [Display(Name = "Note")] Note = 5,
    [Display(Name = "Interest")] Interest = 6
}

public enum VisitStatus
{
    [Display(Name = "Pending")] Pending = 0,
    [Display(Name = "Confirmed")] Confirmed = 1,
    [Display(Name = "Completed")] Completed = 2,
    [Display(Name = "Cancelled")] Cancelled = 3,
    [Display(Name = "No-show")] NoShow = 4
}

public enum FollowUpType
{
    [Display(Name = "Phone call")] Call = 0,
    [Display(Name = "Meeting")] Meeting = 1,
    [Display(Name = "Email")] Email = 2,
    [Display(Name = "WhatsApp")] WhatsApp = 3,
    [Display(Name = "Site visit")] Visit = 4,
    [Display(Name = "Other")] Other = 5
}
