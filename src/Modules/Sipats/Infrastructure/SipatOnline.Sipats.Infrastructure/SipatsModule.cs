using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Infrastructure;
using SipatOnline.Sipats.Application.Sipats;
using SipatOnline.Sipats.Application.TrainingLinks;
using SipatOnline.Sipats.Application.Window;
using SipatOnline.Sipats.Contracts;
using SipatOnline.Sipats.Infrastructure.Adapters;
using SipatOnline.Sipats.Infrastructure.Persistence;

namespace SipatOnline.Sipats.Infrastructure;

/// <summary>Everything the Sipats module needs in the container. The host adds it with one call.</summary>
public static class SipatsModule
{
    public static IServiceCollection AddSipatsModule(this IServiceCollection services)
    {
        services.AddScoped<ISipatEventStore, EfSipatEventStore>();
        services.AddScoped<ISipatEventAudiences, SipatEventAudiences>();
        services.AddScoped<ITrainingDrafts, TrainingDrafts>();
        services.AddScoped<ITrainingRecords, TrainingRecords>();
        services.AddScoped<IPublishedTrainings, PublishedTrainings>();
        // every door that changes a training asks it whether the training ended, or would end after the company's last day
        services.AddScoped<ITrainingWindow, TrainingWindow>();
        services.AddScoped<SipatEventAccess>();
        services.AddScoped<SipatEventJournal>();
        services.AddScoped<SipatEventCreation>();
        services.AddScoped<ManagedSipatEvents>();
        services.AddScoped<ITrainingAddresses, EfTrainingAddresses>();
        services.AddScoped<IValidator<SipatEventDataRequest>, SipatEventDataRequestValidator>();
        services.AddScoped<IValidator<ListSipatEventsRequest>, ListSipatEventsRequestValidator>();
        services.AddUseCases(typeof(CreateSipatEvent).Assembly);
        return services;
    }
}
