using Microsoft.EntityFrameworkCore;
using TestingPlatform.Domain.Models;
using TestingPlatform.Domain.Enums;

namespace TestingPlatform.Infrastructure.Data;

public class AppDbContext : DbContext
{
	public DbSet<User> Users => Set<User>();
	public DbSet<Student> Students => Set<Student>();
	public DbSet<Project> Projects => Set<Project>();
	public DbSet<Group> Groups => Set<Group>();
	public DbSet<Direction> Directions => Set<Direction>();
	public DbSet<Course> Courses => Set<Course>();
	public DbSet<Test> Tests { get; set; }
	public DbSet<Question> Questions { get; set; }
	public DbSet<Answer> Answers { get; set; }
	public DbSet<Attempt> Attempts { get; set; }
	public DbSet<UserAttemptAnswer> UserAttemptAnswers { get; set; }
	public DbSet<UserSelectedOption> UserSelectedOptions { get; set; }
	public DbSet<UserTextAnswer> UserTextAnswers { get; set; }
	public DbSet<TestResult> TestResults { get; set; }
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

	protected override void OnModelCreating(ModelBuilder modelBuilder)
	{

		modelBuilder.Entity<User>(e =>
		{
			e.HasKey(x => x.Id);
			e.HasIndex(x => x.Login).IsUnique();
			e.HasIndex(x => x.Email).IsUnique();
			e.Property(x => x.Login).IsRequired();
			e.Property(x => x.Email).IsRequired();
			e.Property(x => x.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
			e.HasOne(x => x.Student)
				.WithOne(s => s.User)
				.HasForeignKey<Student>(s => s.UserId)
				.OnDelete(DeleteBehavior.Cascade);
            e.HasData(
			new User
			{
            Id = 100,
            FirstName = "Иван",
            MiddleName = "Иванович",
            LastName = "Иванов",
            Login = "manager",
            Email = "manager@local",
            PasswordHash = "$2a$11$pThhbbceEToQ9dK9L/7yo.hZ/hi6Kg4mlXa5Z0X8T3OF6100wHGUW", // manager
            Role = UserRole.Manager,
            CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
			});
        });
		modelBuilder.Entity<Student>(e =>
		{
			e.HasKey(x => x.Id);
			e.Property(x => x.Phone).HasMaxLength(30).IsRequired(); ;
			e.Property(x => x.VkProfileLink).IsRequired();
		});
		modelBuilder.Entity<Direction>(e =>
		{
			e.HasKey(x => x.Id);
			e.Property(x => x.Name).IsRequired();
			e.HasIndex(x => x.Name).IsUnique();
		});
		modelBuilder.Entity<Course>(e =>
		{
			e.HasKey(x => x.Id);
			e.Property(x => x.Name).IsRequired();
			e.HasIndex(x => x.Name).IsUnique();
		});
		modelBuilder.Entity<Project>(e =>
		{
			e.HasKey(x => x.Id);
			e.Property(x => x.Name).IsRequired();
			e.HasIndex(x => x.Name).IsUnique();
		});
		modelBuilder.Entity<Group>(e =>
		{
			e.HasKey(x => x.Id);
			e.Property(x => x.Name).IsRequired();
			e.HasIndex(x => x.Name).IsUnique();

			e.HasOne(x => x.Direction)
				.WithMany(d => d.Groups)
				.HasForeignKey(x => x.DirectionId)
				.OnDelete(DeleteBehavior.Restrict);

			e.HasOne(x => x.Course)
				.WithMany(c => c.Groups)
				.HasForeignKey(x => x.CourseId)
				.OnDelete(DeleteBehavior.Restrict);

			e.HasOne(x => x.Project)
				.WithMany(p => p.Groups)
				.HasForeignKey(x => x.ProjectId)
				.OnDelete(DeleteBehavior.Restrict);

		});

		modelBuilder.Entity<Test>(e =>
		{
			e.Property(x => x.IsRepeatable).HasDefaultValue(false);
			e.Property(x => x.IsPublic).HasDefaultValue(false);
			e.Property(x => x.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");

			e.Property(x => x.Type).HasConversion<string>();

			e.HasMany(t => t.Students).WithMany().UsingEntity(j => j.ToTable("test_students"));
			e.HasMany(t => t.Projects).WithMany().UsingEntity(j => j.ToTable("test_projects"));
			e.HasMany(t => t.Courses).WithMany().UsingEntity(j => j.ToTable("test_courses"));
			e.HasMany(t => t.Groups).WithMany().UsingEntity(j => j.ToTable("test_groups"));
			e.HasMany(t => t.Directions).WithMany().UsingEntity(j => j.ToTable("test_directions"));
		});

		modelBuilder.Entity<Question>(e =>
		{
			e.Property(x => x.Text).IsRequired();

			e.Property(x => x.Description).HasMaxLength(2000);

			e.Property(x => x.AnswerType).HasConversion<string>();

			e.Property(x => x.IsScoring).HasDefaultValue(true);

			e.HasIndex(x => new { x.TestId, x.Number }).IsUnique();

			e.HasOne(x => x.Test)
			 .WithMany(t => t.Questions)
			 .HasForeignKey(x => x.TestId)
			 .OnDelete(DeleteBehavior.Cascade);
		});

		modelBuilder.Entity<Answer>(e =>
		{
			e.Property(x => x.Text).IsRequired();

			e.HasOne(x => x.Question)
			 .WithMany(q => q.Answers)
			 .HasForeignKey(x => x.QuestionId)
			 .OnDelete(DeleteBehavior.Cascade);
		});

		modelBuilder.Entity<Attempt>(e =>
		{
			e.Property(x => x.StartedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
			e.HasOne(x => x.Test).WithMany().HasForeignKey(x => x.TestId).OnDelete(DeleteBehavior.Restrict);
			e.HasOne(x => x.Student).WithMany(s => s.Attempts).HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Cascade);
		});

		modelBuilder.Entity<UserAttemptAnswer>(e =>
		{
			e.HasIndex(x => new { x.AttemptId, x.QuestionId }).IsUnique();
			e.HasOne(x => x.Attempt).WithMany(a => a.UserAttemptAnswers).HasForeignKey(x => x.AttemptId).OnDelete(DeleteBehavior.Cascade);
			e.HasOne(x => x.Question).WithMany().HasForeignKey(x => x.QuestionId).OnDelete(DeleteBehavior.Restrict);
		});

		modelBuilder.Entity<UserSelectedOption>(e =>
		{
			e.HasOne(x => x.UserAttemptAnswer).WithMany(u => u.UserSelectedOptions).HasForeignKey(x => x.UserAttemptAnswerId).OnDelete(DeleteBehavior.Cascade);
			e.HasOne(x => x.Answer).WithMany().HasForeignKey(x => x.AnswerId).OnDelete(DeleteBehavior.Restrict);
		});

		modelBuilder.Entity<UserTextAnswer>(e =>
		{
			e.HasOne(x => x.UserAttemptAnswer).WithOne(u => u.UserTextAnswer).HasForeignKey<UserTextAnswer>(x => x.UserAttemptAnswerId).OnDelete(DeleteBehavior.Cascade);
		});

		modelBuilder.Entity<TestResult>(e =>
		{
			e.HasIndex(x => new { x.TestId, x.StudentId, x.AttemptId }).IsUnique();
			e.HasOne(x => x.Test).WithMany().HasForeignKey(x => x.TestId).OnDelete(DeleteBehavior.Restrict);
			e.HasOne(x => x.Attempt).WithMany().HasForeignKey(x => x.AttemptId).OnDelete(DeleteBehavior.Cascade);
			e.HasOne(x => x.Student).WithMany(s => s.TestResults).HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Cascade);
		});
        modelBuilder.Entity<RefreshToken>()
		.HasIndex(rt => rt.TokenHash);

        modelBuilder.Entity<RefreshToken>()
            .HasOne(rt => rt.User)
            .WithMany(u => u.RefreshTokens)
            .HasForeignKey(rt => rt.UserId);
    }
}

