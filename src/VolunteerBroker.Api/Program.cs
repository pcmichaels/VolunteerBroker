using VolunteerBroker.Repositories;
using VolunteerBroker.Repositories.Contracts;
using VolunteerBroker.Repositories.Models;
using VolunteerBroker.Services;
using VolunteerBroker.Services.Hours;
using VolunteerBroker.Services.JobElections;
using VolunteerBroker.Services.Jobs;
using VolunteerBroker.Services.Matching;
using VolunteerBroker.Services.Models;
using VolunteerBroker.Services.Organisation;
using VolunteerBroker.Services.Requests;
using VolunteerBroker.Services.SkillOffers;
using VolunteerBroker.Services.Volunteer;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<SqliteRepositoryOptions>(builder.Configuration.GetSection(SqliteRepositoryOptions.SectionName));
builder.Services.AddVolunteerBrokerRepositories();
builder.Services.AddVolunteerBrokerServices();

builder.Services.AddHealthChecks();
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        var origins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>();
        policy.WithOrigins(origins is { Length: > 0 } ? origins : ["http://localhost:5173"])
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

builder.Services.AddOpenApi();

var app = builder.Build();

await app.Services.InitializeVolunteerBrokerSqliteAsync();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseCors();
app.UseHttpsRedirection();
app.MapHealthChecks("/health");

app.MapGet("/api/volunteers/{volunteerId:guid}/account", async (Guid volunteerId, IVolunteerAccountService service, CancellationToken cancellationToken) =>
{
    var account = await service.GetAccountAsync(volunteerId, cancellationToken);
    return account is null ? Results.NotFound() : Results.Ok(account);
});

app.MapGet("/api/organisations/{organisationId:guid}", async (Guid organisationId, IOrganisationService service, CancellationToken cancellationToken) =>
{
    var dashboard = await service.GetDashboardAsync(organisationId, cancellationToken);
    return dashboard is null ? Results.NotFound() : Results.Ok(dashboard);
});

app.MapPost("/api/organisations/{organisationId:guid}/requests", async (HttpContext httpContext, Guid organisationId, CreateServiceRequestPayload payload, IOrganisationService service, CancellationToken cancellationToken) =>
{
    if (!TryAuthorizeActor(httpContext, "X-Organisation-Id", organisationId, out var authError))
    {
        return authError!;
    }

    var errors = ValidateRequestPayload(payload);
    if (errors.Count > 0)
    {
        return Results.ValidationProblem(errors);
    }

    var request = await service.AddRequestAsync(new CreateServiceRequestInput
    {
        OrganisationId = organisationId,
        RequesterName = payload.RequesterName,
        RequesterContact = payload.RequesterContact,
        BeneficiaryName = payload.BeneficiaryName,
        ServiceType = payload.ServiceType,
        Description = payload.Description,
        HoursRequestedPerWeek = payload.HoursRequestedPerWeek
    }, cancellationToken);

    return Results.Created($"/api/requests/{request.Id}", request);
});

app.MapPost("/api/requests", async (CreateServiceRequestPayload payload, IRequestService service, CancellationToken cancellationToken) =>
{
    var errors = ValidateRequestPayload(payload);
    if (errors.Count > 0)
    {
        return Results.ValidationProblem(errors);
    }

    var request = await service.CreateAsync(new CreateServiceRequestInput
    {
        OrganisationId = payload.OrganisationId,
        RequesterName = payload.RequesterName,
        RequesterContact = payload.RequesterContact,
        BeneficiaryName = payload.BeneficiaryName,
        ServiceType = payload.ServiceType,
        Description = payload.Description,
        HoursRequestedPerWeek = payload.HoursRequestedPerWeek
    }, cancellationToken);

    return Results.Created($"/api/requests/{request.Id}", request);
});

app.MapGet("/api/requests", async (IRequestService service, CancellationToken cancellationToken) =>
{
    var requests = await service.ListAsync(cancellationToken);
    return Results.Ok(requests);
});

app.MapPost("/api/volunteers/{volunteerId:guid}/offers", async (HttpContext httpContext, Guid volunteerId, SkillOfferPayload payload, ISkillOfferService service, CancellationToken cancellationToken) =>
{
    if (!TryAuthorizeActor(httpContext, "X-Volunteer-Id", volunteerId, out var authError))
    {
        return authError!;
    }

    var errors = ValidateSkillOfferPayload(payload);
    if (errors.Count > 0)
    {
        return Results.ValidationProblem(errors);
    }

    try
    {
        var created = await service.CreateAsync(volunteerId, new UpsertSkillOfferInput
        {
            ServiceType = payload.ServiceType,
            HoursAvailablePerWeek = payload.HoursAvailablePerWeek,
            Notes = payload.Notes,
            IsActive = payload.IsActive
        }, cancellationToken);
        return Results.Created($"/api/offers/{created.Id}", created);
    }
    catch (InvalidOperationException exception)
    {
        return Results.BadRequest(new { error = exception.Message });
    }
});

app.MapPut("/api/offers/{offerId:guid}", async (HttpContext httpContext, Guid offerId, SkillOfferPayload payload, ISkillOfferRepository offerRepository, ISkillOfferService service, CancellationToken cancellationToken) =>
{
    var existing = await offerRepository.GetByIdAsync(offerId, cancellationToken);
    if (existing is null)
    {
        return Results.NotFound();
    }

    if (!TryAuthorizeActor(httpContext, "X-Volunteer-Id", existing.VolunteerId, out var authError))
    {
        return authError!;
    }

    var errors = ValidateSkillOfferPayload(payload);
    if (errors.Count > 0)
    {
        return Results.ValidationProblem(errors);
    }

    var updated = await service.UpdateAsync(offerId, new UpsertSkillOfferInput
    {
        ServiceType = payload.ServiceType,
        HoursAvailablePerWeek = payload.HoursAvailablePerWeek,
        Notes = payload.Notes,
        IsActive = payload.IsActive
    }, cancellationToken);

    return updated is null ? Results.NotFound() : Results.Ok(updated);
});

app.MapGet("/api/volunteers/{volunteerId:guid}/offers", async (Guid volunteerId, ISkillOfferService service, CancellationToken cancellationToken) =>
{
    var offers = await service.ListByVolunteerAsync(volunteerId, cancellationToken);
    return Results.Ok(offers);
});

app.MapPost("/api/requests/{requestId:guid}/matches", async (HttpContext httpContext, Guid requestId, CreateMatchPayload payload, IServiceRequestRepository requestRepository, ISkillOfferRepository offerRepository, IMatchingService matchingService, CancellationToken cancellationToken) =>
{
    if (requestId != payload.ServiceRequestId)
    {
        return Results.BadRequest(new { error = "Route request id must match payload service request id." });
    }

    var request = await requestRepository.GetByIdAsync(payload.ServiceRequestId, cancellationToken);
    if (request is null)
    {
        return Results.NotFound();
    }

    var offer = await offerRepository.GetByIdAsync(payload.SkillOfferId, cancellationToken);
    if (offer is null)
    {
        return Results.BadRequest(new { error = "Skill offer was not found." });
    }

    var orgAuthorized = request.OrganisationId.HasValue && TryAuthorizeActor(httpContext, "X-Organisation-Id", request.OrganisationId.Value, out _);
    var volunteerAuthorized = TryAuthorizeActor(httpContext, "X-Volunteer-Id", offer.VolunteerId, out _);
    if (!orgAuthorized && !volunteerAuthorized)
    {
        return Results.Unauthorized();
    }

    try
    {
        var match = await matchingService.CreateMatchAsync(new CreateRequestMatchInput
        {
            ServiceRequestId = payload.ServiceRequestId,
            SkillOfferId = payload.SkillOfferId,
        }, cancellationToken);

        return Results.Created($"/api/requests/{payload.ServiceRequestId}/matches/{match.Id}", match);
    }
    catch (InvalidOperationException exception)
    {
        return Results.BadRequest(new { error = exception.Message });
    }
});

app.MapGet("/api/requests/{requestId:guid}/matches", async (Guid requestId, IMatchingService service, CancellationToken cancellationToken) =>
{
    var matches = await service.ListRequestMatchesAsync(requestId, cancellationToken);
    return Results.Ok(matches);
});

app.MapGet("/api/volunteers/{volunteerId:guid}/matches", async (Guid volunteerId, IMatchingService service, CancellationToken cancellationToken) =>
{
    var matches = await service.ListVolunteerMatchesAsync(volunteerId, cancellationToken);
    return Results.Ok(matches);
});

app.MapGet("/api/hours/summary", async (IHourLedgerService service, CancellationToken cancellationToken) =>
{
    var summary = await service.GetGlobalSummaryAsync(cancellationToken);
    return Results.Ok(summary);
});

app.MapGet("/api/hours/requests/{requestId:guid}", async (Guid requestId, IHourLedgerService service, CancellationToken cancellationToken) =>
{
    var summary = await service.GetRequestSummaryAsync(requestId, cancellationToken);
    return Results.Ok(summary);
});

app.MapGet("/api/hours/organisations/{organisationId:guid}/requests", async (Guid organisationId, IHourLedgerService service, CancellationToken cancellationToken) =>
{
    var report = await service.GetOrganisationRequestReportsAsync(organisationId, cancellationToken);
    return Results.Ok(report);
});

app.MapGet("/api/hours/volunteers/{volunteerId:guid}/requests", async (Guid volunteerId, IHourLedgerService service, CancellationToken cancellationToken) =>
{
    var report = await service.GetVolunteerRequestReportsAsync(volunteerId, cancellationToken);
    return Results.Ok(report);
});

app.MapGet("/api/jobs/available", async (IJobService service, CancellationToken cancellationToken) =>
{
    var jobs = await service.ListAvailableAsync(DateTime.UtcNow, cancellationToken);
    return Results.Ok(jobs);
});

app.MapGet("/api/organisations/{organisationId:guid}/jobs", async (HttpContext httpContext, Guid organisationId, IJobService service, CancellationToken cancellationToken) =>
{
    if (!TryAuthorizeActor(httpContext, "X-Organisation-Id", organisationId, out var authError))
    {
        return authError!;
    }

    var jobs = await service.ListByOrganisationAsync(organisationId, cancellationToken);
    return Results.Ok(jobs);
});

app.MapPost("/api/organisations/{organisationId:guid}/jobs", async (HttpContext httpContext, Guid organisationId, CreateJobPayload payload, IJobService service, CancellationToken cancellationToken) =>
{
    if (!TryAuthorizeActor(httpContext, "X-Organisation-Id", organisationId, out var authError))
    {
        return authError!;
    }

    var errors = ValidateCreateOrUpdateJobPayload(payload);
    if (errors.Count > 0)
    {
        return Results.ValidationProblem(errors);
    }

    try
    {
        var created = await service.CreateAsync(organisationId, payload.ToInput(), cancellationToken);
        return Results.Created($"/api/organisations/{organisationId}/jobs/{created.Id}", created);
    }
    catch (InvalidOperationException exception)
    {
        return Results.BadRequest(new { error = exception.Message });
    }
});

app.MapPut("/api/organisations/{organisationId:guid}/jobs/{jobId:guid}", async (HttpContext httpContext, Guid organisationId, Guid jobId, CreateJobPayload payload, IJobService service, CancellationToken cancellationToken) =>
{
    if (!TryAuthorizeActor(httpContext, "X-Organisation-Id", organisationId, out var authError))
    {
        return authError!;
    }

    var errors = ValidateCreateOrUpdateJobPayload(payload);
    if (errors.Count > 0)
    {
        return Results.ValidationProblem(errors);
    }

    try
    {
        var updated = await service.UpdateAsync(organisationId, jobId, payload.ToInput(), cancellationToken);
        return updated is null ? Results.NotFound() : Results.Ok(updated);
    }
    catch (InvalidOperationException exception)
    {
        return Results.BadRequest(new { error = exception.Message });
    }
});

app.MapPost("/api/jobs/{jobId:guid}/elections", async (HttpContext httpContext, Guid jobId, CreateJobElectionPayload payload, IJobElectionService service, CancellationToken cancellationToken) =>
{
    if (!TryAuthorizeActor(httpContext, "X-Volunteer-Id", payload.VolunteerId, out var authError))
    {
        return authError!;
    }

    var errors = ValidateCreateJobElectionPayload(payload);
    if (errors.Count > 0)
    {
        return Results.ValidationProblem(errors);
    }

    try
    {
        var created = await service.ElectAsync(payload.VolunteerId, jobId, new CreateJobElectionInput
        {
            ElectionType = payload.ElectionType,
            CommittedHoursPerWeek = payload.CommittedHoursPerWeek,
            CommittedTaskScope = payload.CommittedTaskScope,
        }, cancellationToken);
        return Results.Created($"/api/jobs/{jobId}/elections/{created.Id}", created);
    }
    catch (InvalidOperationException exception)
    {
        return Results.BadRequest(new { error = exception.Message });
    }
});

app.MapGet("/api/volunteers/{volunteerId:guid}/jobs/completed", async (HttpContext httpContext, Guid volunteerId, IJobElectionService service, CancellationToken cancellationToken) =>
{
    if (!TryAuthorizeActor(httpContext, "X-Volunteer-Id", volunteerId, out var authError))
    {
        return authError!;
    }

    var summary = await service.ListCompletedJobsAsync(volunteerId, cancellationToken);
    return Results.Ok(summary);
});

app.Run();

static Dictionary<string, string[]> ValidateRequestPayload(CreateServiceRequestPayload payload)
{
    var errors = new Dictionary<string, string[]>();
    if (string.IsNullOrWhiteSpace(payload.RequesterName))
    {
        errors[nameof(payload.RequesterName)] = ["Requester name is required."];
    }
    else if (payload.RequesterName.Trim().Length > 120)
    {
        errors[nameof(payload.RequesterName)] = ["Requester name must be 120 characters or fewer."];
    }

    if (string.IsNullOrWhiteSpace(payload.RequesterContact))
    {
        errors[nameof(payload.RequesterContact)] = ["Requester contact is required."];
    }
    else if (payload.RequesterContact.Trim().Length > 200)
    {
        errors[nameof(payload.RequesterContact)] = ["Requester contact must be 200 characters or fewer."];
    }

    if (string.IsNullOrWhiteSpace(payload.BeneficiaryName))
    {
        errors[nameof(payload.BeneficiaryName)] = ["Beneficiary name is required."];
    }
    else if (payload.BeneficiaryName.Trim().Length > 120)
    {
        errors[nameof(payload.BeneficiaryName)] = ["Beneficiary name must be 120 characters or fewer."];
    }

    if (string.IsNullOrWhiteSpace(payload.ServiceType))
    {
        errors[nameof(payload.ServiceType)] = ["Service type is required."];
    }
    else if (payload.ServiceType.Trim().Length > 120)
    {
        errors[nameof(payload.ServiceType)] = ["Service type must be 120 characters or fewer."];
    }

    if (payload.Description.Trim().Length > 500)
    {
        errors[nameof(payload.Description)] = ["Description must be 500 characters or fewer."];
    }

    if (payload.HoursRequestedPerWeek <= 0 || payload.HoursRequestedPerWeek > 168)
    {
        errors[nameof(payload.HoursRequestedPerWeek)] = ["Hours requested must be between 0 and 168."];
    }
    return errors;
}

static Dictionary<string, string[]> ValidateSkillOfferPayload(SkillOfferPayload payload)
{
    var errors = new Dictionary<string, string[]>();
    if (string.IsNullOrWhiteSpace(payload.ServiceType))
    {
        errors[nameof(payload.ServiceType)] = ["Service type is required."];
    }
    else if (payload.ServiceType.Trim().Length > 120)
    {
        errors[nameof(payload.ServiceType)] = ["Service type must be 120 characters or fewer."];
    }

    if (payload.HoursAvailablePerWeek <= 0 || payload.HoursAvailablePerWeek > 168)
    {
        errors[nameof(payload.HoursAvailablePerWeek)] = ["Hours available must be between 0 and 168."];
    }

    if (payload.Notes.Trim().Length > 500)
    {
        errors[nameof(payload.Notes)] = ["Notes must be 500 characters or fewer."];
    }
    return errors;
}

static Dictionary<string, string[]> ValidateCreateOrUpdateJobPayload(CreateJobPayload payload)
{
    var errors = new Dictionary<string, string[]>();
    if (string.IsNullOrWhiteSpace(payload.RequestorContact))
    {
        errors[nameof(payload.RequestorContact)] = ["Requestor contact is required."];
    }
    else if (payload.RequestorContact.Trim().Length > 200)
    {
        errors[nameof(payload.RequestorContact)] = ["Requestor contact must be 200 characters or fewer."];
    }

    if (string.IsNullOrWhiteSpace(payload.Title))
    {
        errors[nameof(payload.Title)] = ["Title is required."];
    }
    else if (payload.Title.Trim().Length > 160)
    {
        errors[nameof(payload.Title)] = ["Title must be 160 characters or fewer."];
    }

    if (payload.Description.Trim().Length > 1000)
    {
        errors[nameof(payload.Description)] = ["Description must be 1000 characters or fewer."];
    }

    var hasHours = payload.HoursPerWeek.HasValue;
    var hasTaskDefinition = !string.IsNullOrWhiteSpace(payload.TaskDefinition);
    if (hasHours == hasTaskDefinition)
    {
        errors[nameof(payload.HoursPerWeek)] = ["Provide exactly one of hoursPerWeek or taskDefinition."];
    }

    if (hasHours && (payload.HoursPerWeek <= 0 || payload.HoursPerWeek > 168))
    {
        errors[nameof(payload.HoursPerWeek)] = ["Hours per week must be between 0 and 168."];
    }

    if (hasTaskDefinition && payload.TaskDefinition!.Trim().Length > 1000)
    {
        errors[nameof(payload.TaskDefinition)] = ["Task definition must be 1000 characters or fewer."];
    }

    if (payload.EndUtc.HasValue && payload.EndUtc.Value < payload.StartUtc)
    {
        errors[nameof(payload.EndUtc)] = ["End date must be equal to or later than start date."];
    }

    return errors;
}

static Dictionary<string, string[]> ValidateCreateJobElectionPayload(CreateJobElectionPayload payload)
{
    var errors = new Dictionary<string, string[]>();
    if (payload.VolunteerId == Guid.Empty)
    {
        errors[nameof(payload.VolunteerId)] = ["Volunteer id is required."];
    }

    if (!string.Equals(payload.ElectionType, "Whole", StringComparison.OrdinalIgnoreCase) &&
        !string.Equals(payload.ElectionType, "Partial", StringComparison.OrdinalIgnoreCase))
    {
        errors[nameof(payload.ElectionType)] = ["Election type must be Whole or Partial."];
    }

    if (string.Equals(payload.ElectionType, "Partial", StringComparison.OrdinalIgnoreCase))
    {
        var hasHours = payload.CommittedHoursPerWeek.HasValue && payload.CommittedHoursPerWeek.Value > 0;
        var hasTaskScope = !string.IsNullOrWhiteSpace(payload.CommittedTaskScope);
        if (!hasHours && !hasTaskScope)
        {
            errors[nameof(payload.CommittedHoursPerWeek)] = ["Partial election requires hours or task scope."];
        }
    }

    if (payload.CommittedHoursPerWeek.HasValue &&
        (payload.CommittedHoursPerWeek <= 0 || payload.CommittedHoursPerWeek > 168))
    {
        errors[nameof(payload.CommittedHoursPerWeek)] = ["Committed hours must be between 0 and 168."];
    }

    if (!string.IsNullOrWhiteSpace(payload.CommittedTaskScope) &&
        payload.CommittedTaskScope.Trim().Length > 1000)
    {
        errors[nameof(payload.CommittedTaskScope)] = ["Committed task scope must be 1000 characters or fewer."];
    }

    return errors;
}

static bool TryAuthorizeActor(HttpContext httpContext, string headerName, Guid expectedId, out IResult? error)
{
    if (!httpContext.Request.Headers.TryGetValue(headerName, out var values) || values.Count == 0)
    {
        error = Results.Unauthorized();
        return false;
    }

    if (!Guid.TryParse(values[0], out var actorId) || actorId != expectedId)
    {
        error = Results.Unauthorized();
        return false;
    }

    error = null;
    return true;
}

public sealed record CreateServiceRequestPayload(
    Guid? OrganisationId,
    string RequesterName,
    string RequesterContact,
    string BeneficiaryName,
    string ServiceType,
    string Description,
    decimal HoursRequestedPerWeek);

public sealed record SkillOfferPayload(
    string ServiceType,
    decimal HoursAvailablePerWeek,
    string Notes,
    bool IsActive);

public sealed record CreateMatchPayload(
    Guid ServiceRequestId,
    Guid SkillOfferId);

public sealed record CreateJobPayload(
    string RequestorName,
    string RequestorContact,
    Guid? LegacyServiceRequestId,
    string Title,
    string Description,
    decimal? HoursPerWeek,
    string? TaskDefinition,
    DateTime StartUtc,
    DateTime? EndUtc,
    string Status)
{
    public UpsertJobInput ToInput() => new()
    {
        RequestorType = "Organisation",
        RequestorName = RequestorName,
        RequestorContact = RequestorContact,
        LegacyServiceRequestId = LegacyServiceRequestId,
        Title = Title,
        Description = Description,
        HoursPerWeek = HoursPerWeek,
        TaskDefinition = TaskDefinition,
        StartUtc = StartUtc,
        EndUtc = EndUtc,
        Status = Status,
    };
}

public sealed record CreateJobElectionPayload(
    Guid VolunteerId,
    string ElectionType,
    decimal? CommittedHoursPerWeek,
    string? CommittedTaskScope);

public partial class Program;
