using Microsoft.Extensions.DependencyInjection;
using VolunteerBroker.Services.Hours;
using VolunteerBroker.Services.JobElections;
using VolunteerBroker.Services.Jobs;
using VolunteerBroker.Services.Matching;
using VolunteerBroker.Services.Organisation;
using VolunteerBroker.Services.Requests;
using VolunteerBroker.Services.SkillOffers;
using VolunteerBroker.Services.Volunteer;

namespace VolunteerBroker.Services;

public static class DependencyInjection
{
    public static IServiceCollection AddVolunteerBrokerServices(this IServiceCollection services)
    {
        services.AddScoped<IVolunteerAccountService, VolunteerAccountService>();
        services.AddScoped<IOrganisationService, OrganisationService>();
        services.AddScoped<ISkillOfferService, SkillOfferService>();
        services.AddScoped<IRequestService, RequestService>();
        services.AddScoped<IMatchingService, MatchingService>();
        services.AddScoped<IHourLedgerService, HourLedgerService>();
        services.AddScoped<IJobService, JobService>();
        services.AddScoped<IJobElectionService, JobElectionService>();
        return services;
    }
}
