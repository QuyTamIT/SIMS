using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SIMS.Persistence.Identity;
using SIMS.Application.Dashboards;
using SIMS.Persistence.Dashboards;
using SIMS.Application.Students;
using SIMS.Persistence.Students;
using SIMS.Application.Faculties;
using SIMS.Persistence.Faculties;
using SIMS.Application.Departments;
using SIMS.Application.Semesters;
using SIMS.Persistence.Semesters;
using SIMS.Persistence.Departments;
using SIMS.Application.Academics;
using SIMS.Persistence.Common;
using SIMS.Application.Courses;
using SIMS.Persistence.Courses;
using SIMS.Application.Portals;
using SIMS.Persistence.Portals;
using SIMS.Application.Workflows;
using SIMS.Persistence.Workflows;
using SIMS.Application.Accounts;
using SIMS.Application.Notifications;
using SIMS.Persistence.Notifications;

namespace SIMS.Persistence;

public static class DependencyInjection
{
    public static IServiceCollection AddPersistence(
        this IServiceCollection services, IConfiguration configuration, bool isDevelopment = false)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "ConnectionStrings:DefaultConnection must be configured.");
        }

        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlServer(connectionString));
        services.AddScoped<IDashboardQueries, DashboardQueries>();
        services.AddScoped<IAdminStudentDashboardQueries, AdminStudentDashboardQueries>();
        services.AddScoped<IStudentStore, StudentStore>();
        services.AddScoped<IStudentManagementService, StudentManagementService>();
        services.AddScoped<IFacultyStore, FacultyStore>();
        services.AddScoped<IFacultyManagementService, FacultyManagementService>();
        services.AddScoped<IFacultyTransactionFactory, FacultyTransactionFactory>();
        services.AddScoped<IDepartmentStore, DepartmentStore>();
        services.AddScoped<ISemesterNamingStore, SemesterNamingStore>();
        services.AddScoped<IDepartmentManagementService, DepartmentManagementService>();
        services.AddScoped<IAcademicTransactions, AcademicTransactions>();
        services.AddScoped<ICourseStore, CourseStore>();
        services.AddScoped<ICourseManagementService, CourseManagementService>();
        services.AddScoped<ITeachingAssignmentService, TeachingAssignmentService>();
        services.AddScoped<ITeachingBatchService, TeachingBatchService>();
        services.AddScoped<IAcademicPortalQueries, AcademicPortalQueries>();
        var gradePolicy=new GradePolicy();configuration.GetSection("GradePolicy").Bind(gradePolicy);gradePolicy.ValidateConfiguration();
        services.AddSingleton(gradePolicy);
        services.AddScoped<IWorkflowStore,WorkflowStore>();
        services.AddScoped<IAcademicWorkflowService,AcademicWorkflowService>();
        services.AddScoped<IGradeBatchService,GradeBatchService>();
        services.AddScoped<IWorkflowReports,WorkflowReports>();
        services.AddScoped<IWorkQueueQueries,WorkQueueQueries>();
        services.AddScoped<SIMS.Application.Accounts.IAccountManagement,SIMS.Persistence.Accounts.AccountManagement>();
        services.AddScoped<SIMS.Application.Accounts.IAccountAccessRequestService,SIMS.Persistence.Accounts.AccountAccessRequestService>();
        services.AddScoped<SIMS.Application.Accounts.IPasswordRecoveryService,SIMS.Persistence.Accounts.PasswordRecoveryService>();
        services.AddScoped<SIMS.Application.Accounts.IProfileProvisioning,SIMS.Application.Accounts.ProfileProvisioning>();
        services.Configure<EmailOptions>(configuration.GetSection(EmailOptions.SectionName));
        services.AddScoped<IAccountEmailTemplateRenderer, VietnameseEmailTemplateRenderer>();
        services.AddScoped<IEmailSender, SmtpAndDevelopmentEmailSender>();
        services.AddScoped<IAccountNotificationService, AccountNotificationService>();
        services.AddScoped<SIMS.Application.Transfers.IAcademicTransfers,SIMS.Persistence.Transfers.AcademicTransfers>();
        services.Configure<DataProtectionTokenProviderOptions>(options=>options.TokenLifespan=TimeSpan.FromMinutes(30));
        services.Configure<PasswordRecoveryTokenProviderOptions>(options=>options.TokenLifespan=TimeSpan.FromMinutes(30));

        // Callers must explicitly opt into Development; omitted environment always keeps strong rules.
        var passwordPolicy = isDevelopment
            ? SIMS.Application.Accounts.AccountPasswordPolicy.Development
            : SIMS.Application.Accounts.AccountPasswordPolicy.Production;
        services.AddSingleton(passwordPolicy);
        services.AddIdentity<AppUser, IdentityRole>(options =>
            {
                // Preserve the imported Identity key lengths; the model maps them explicitly.
                options.Stores.MaxLengthForKeys = 0;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
                options.Password.RequiredLength = passwordPolicy.MinimumLength;
                options.Password.RequiredUniqueChars = 1;
                options.Password.RequireUppercase = passwordPolicy.RequireComplexity;
                options.Password.RequireLowercase = passwordPolicy.RequireComplexity;
                options.Password.RequireDigit = passwordPolicy.RequireComplexity;
                options.Password.RequireNonAlphanumeric = passwordPolicy.RequireComplexity;
            })
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddSignInManager<ActiveSignInManager>()
            .AddDefaultTokenProviders()
            .AddTokenProvider<PasswordRecoveryTokenProvider>(PasswordRecoveryTokenProvider.ProviderName)
            .AddPasswordValidator<MaximumPasswordLengthValidator>();

        return services;
    }
}
