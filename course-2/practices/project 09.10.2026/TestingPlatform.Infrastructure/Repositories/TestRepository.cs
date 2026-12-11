using AutoMapper;
using Microsoft.EntityFrameworkCore;
using TestingPlatform.Application.Dtos;
using TestingPlatform.Application.Interfaces;
using TestingPlatform.Domain.Enums;
using TestingPlatform.Domain.Models;
using TestingPlatform.Infrastructure.Data;
using TestingPlatform.Infrastructure.Exceptions;

namespace TestingPlatform.Infrastructure.Repositories;

public class TestRepository(AppDbContext appDbContext, IMapper mapper) : ITestRepository
{
    public async Task<IEnumerable<TestDto>> GetAllAsync(bool? isPublic, List<int> groupIds, List<int> studentIds)
    {
        await RefreshPublicationStatusesAsync();
        // Формируем базовый запрос к таблице Tests.
        // OrderByDescending - сортируем тесты по дате публикации (новые сверху),
        // ThenBy - вторичная сортировка по названию
        // AsNoTracking - отключаем отслеживание, так как данные только читаются.
        // AsQueryable - делаем запрос динамическим, чтобы добавлять фильтры по условиям.
        var tests = appDbContext.Tests
            .OrderByDescending(t => t.PublishedAt)
            .ThenBy(t => t.Title)
            .AsNoTracking()
            .AsQueryable();

        // Если задан параметр публичности, добавляем фильтр по полю IsPublic.
        // Where - добавляет условие, но запрос пока не выполняется (отложенное выполнение).
        if (isPublic is not null)
            tests = tests.Where(t => t.IsPublic == isPublic);

        // Если переданы идентификаторы групп, выбираем тесты, связанные с этими группами.
        // Any - проверяет, есть ли у теста хотя бы одна группа с подходящим Id.
        if (groupIds.Any())
            tests = tests.Where(t => t.Groups.Any(g => groupIds.Contains(g.Id)));

        // Аналогично фильтруем по студентам.
        // Выбираем тесты, где хотя бы один студент совпадает с переданным списком.
        if (studentIds.Any())
            tests = tests.Where(t => t.Students.Any(s => studentIds.Contains(s.Id)));

        return mapper.Map<IEnumerable<TestDto>>(await tests.ToListAsync());
    }
    public async Task<IEnumerable<TestDto>> GetAllForStudent(int studentId)
    {
        await RefreshPublicationStatusesAsync();
        var tests = await appDbContext.Tests
            // Первый фильтр: выбираем только публичные тесты.
            .Where(t => t.IsPublic)

            // Второй фильтр: оставляем тесты, доступные конкретному студенту.
            // Условие объединяет несколько вариантов доступа:
            .Where(t =>
                // Студент напрямую привязан к тесту (t.Students содержит его Id).
                t.Students.Any(s => s.Id == studentId)

                // Студент входит в группу, относящуюся к курсу, связанному с тестом.
                || t.Courses.Any(c => c.Groups.Any(g => g.Students.Any(s => s.Id == studentId)))

                // Студент входит в группу, относящуюся к проекту, связанному с тестом.
                || t.Projects.Any(p => p.Groups.Any(g => g.Students.Any(s => s.Id == studentId)))

                // Студент входит в группу, относящуюся к направлению, связанному с тестом.
                || t.Directions.Any(d => d.Groups.Any(g => g.Students.Any(s => s.Id == studentId)))
            )
            .ToListAsync();

        return mapper.Map<IEnumerable<TestDto>>(tests);
    }

    public async Task<TestDto> GetByIdAsync(int id)
    {
        await RefreshPublicationStatusesAsync();
        var test = await appDbContext.Tests
            // Include - подгружаем связанные коллекции.
            .Include(test => test.Directions)
            .Include(test => test.Courses)
            .Include(test => test.Groups)
            .Include(test => test.Projects)
            .Include(test => test.Students)
                // ThenInclude - используется для подгрузки вложенных связей.
                // Здесь для каждого студента загружается его связанный объект User.
                .ThenInclude(student => student.User)

            // AsNoTracking - отключаем отслеживание изменений, так как данные нужны только для чтения.
            // Это повышает производительность и снижает нагрузку на контекст.
            .AsNoTracking()

            // FirstOrDefaultAsync -- выполняет запрос и возвращает первый найденный тест с указанным Id.
            // Если тест не найден -- возвращает null (а не выбрасывает исключение).
            .FirstOrDefaultAsync(test => test.Id == id);

        if (test == null)
        {
            throw new EntityNotFoundException("Тест не найден.");
        }

        return mapper.Map<TestDto>(test);
    }

    public async Task<int> CreateAsync(TestDto testDto)
    {
        var test = mapper.Map<Test>(testDto);

        var testId = await appDbContext.AddAsync(test);

        await UpdateMembersTest(test, testDto);

        await appDbContext.SaveChangesAsync();

        return testId.Entity.Id;
    }

    public async Task UpdateAsync(TestDto testDto)
    {
        var test = await appDbContext.Tests.FirstOrDefaultAsync(test => test.Id == testDto.Id);

        if (test == null)
        {
            throw new EntityNotFoundException("Тест не найден.");
        }

        test.Title = testDto.Title;
        test.Description = testDto.Description;
        test.IsRepeatable = testDto.IsRepeatable;
        test.Type = testDto.Type.ToString();
        test.PublishedAt = testDto.PublishedAt;
        test.Deadline = testDto.Deadline;
        test.DurationMinutes = testDto.DurationMinutes;
        test.IsPublic = testDto.IsPublic;
        test.PassingScore = testDto.PassingScore;
        test.MaxAttempts = testDto.MaxAttempts;

        await UpdateMembersTest(test, testDto);

        await appDbContext.SaveChangesAsync();
    }


    public async Task DeleteAsync(int id)
    {
        // Пытаемся найти тест по переданному идентификатору.
        // FirstOrDefaultAsync -- выполняет SQL-запрос SELECT с фильтром WHERE Id = id
        // и возвращает найденный объект или null, если запись отсутствует.
        var test = await appDbContext.Tests.FirstOrDefaultAsync(test => test.Id == id);

        // Проверяем, найден ли тест.
        // Если объект не найден, выбрасываем исключение с сообщением.
        if (test == null)
        {
            throw new EntityNotFoundException("Тест не найден.");
        }

        // Помечаем объект для удаления.
        // Remove() не выполняет SQL-запрос сразу -- он только сообщает EF Core,
        // что данный объект должен быть удален при следующем сохранении.
        appDbContext.Tests.Remove(test);

        // Сохраняем изменения в базе.
        // EF Core выполнит SQL-запрос DELETE для указанной записи.
        await appDbContext.SaveChangesAsync();
    }

    public async Task<IEnumerable<TestDto>> GetTopRecentAsync(int count = 5)
    {
        await RefreshPublicationStatusesAsync();
        // Формируем запрос к таблице Tests.
        // AsNoTracking() - отключаем отслеживание изменений, 
        // так как данные нужны только для чтения (ускоряет выполнение запроса).
        var tests = await appDbContext.Tests.AsNoTracking()

            // OrderByDescending - сортируем тесты по дате публикации (от новых к старым).
            // Самые свежие тесты окажутся первыми.
            .OrderByDescending(t => t.PublishedAt)

            // ThenByDescending - дополнительная сортировка по Id.
            // Используется, если PublishedAt совпадает (чтобы новые записи шли раньше).
            .ThenByDescending(t => t.Id)

            // Take(count) - берём только указанное количество записей (по умолчанию 5).
            // Это эквивалент SQL-запроса с LIMIT или TOP.
            .Take(count)

            // ToListAsync() - выполняем запрос к базе данных и получаем результаты в виде списка.
            .ToListAsync();

        return mapper.Map<IEnumerable<TestDto>>(tests);
    }
    private async Task UpdateMembersTest(Test test, TestDto testDto)
    {
        // Получаем идентификаторы связанных сущностей из DTO.
        // Select -- выбираем Id, Where -- фильтруем только положительные, Distinct -- убираем дубли.
        // Если коллекция отсутствует, возвращаем пустой массив (Array.Empty<int>()).
        var studentIds = testDto.Students?.Select(x => x.Id).Where(id => id > 0).Distinct().ToArray() ?? Array.Empty<int>();
        var groupIds = testDto.Groups?.Select(x => x.Id).Where(id => id > 0).Distinct().ToArray() ?? Array.Empty<int>();
        var courseIds = testDto.Courses?.Select(x => x.Id).Where(id => id > 0).Distinct().ToArray() ?? Array.Empty<int>();
        var directionIds = testDto.Directions?.Select(x => x.Id).Where(id => id > 0).Distinct().ToArray() ?? Array.Empty<int>();
        var projectIds = testDto.Projects?.Select(x => x.Id).Where(id => id > 0).Distinct().ToArray() ?? Array.Empty<int>();

        // Если сущность Test не отслеживается контекстом (Detached),
        // прикрепляем её вручную, чтобы EF Core мог работать с навигационными свойствами.
        if (appDbContext.Entry(test).State == EntityState.Detached)
            appDbContext.Attach(test);

        // === Работа со студентами ===
        // Загружаем коллекцию Students, очищаем текущие связи и добавляем новые.
        await appDbContext.Entry(test).Collection(t => t.Students).LoadAsync();
        test.Students.Clear();
        if (studentIds.Length > 0)
        {
            // Загружаем студентов по их Id (WHERE Id IN (...))
            var students = await appDbContext.Students
                .Where(s => studentIds.Contains(s.Id))
                .ToListAsync();
            // Добавляем студентов к тесту.
            foreach (var s in students)
                test.Students.Add(s);
        }

        // === Работа с группами ===
        await appDbContext.Entry(test).Collection(t => t.Groups).LoadAsync();
        test.Groups.Clear();
        if (groupIds.Length > 0)
        {
            var groups = await appDbContext.Groups
                .Where(g => groupIds.Contains(g.Id))
                .ToListAsync();
            foreach (var g in groups)
                test.Groups.Add(g);
        }

        // === Работа с курсами ===
        await appDbContext.Entry(test).Collection(t => t.Courses).LoadAsync();
        test.Courses.Clear();
        if (courseIds.Length > 0)
        {
            var courses = await appDbContext.Courses
                .Where(c => courseIds.Contains(c.Id))
                .ToListAsync();
            foreach (var c in courses)
                test.Courses.Add(c);
        }

        // === Работа с направлениями ===
        await appDbContext.Entry(test).Collection(t => t.Directions).LoadAsync();
        test.Directions.Clear();
        if (directionIds.Length > 0)
        {
            var directions = await appDbContext.Directions
                .Where(d => directionIds.Contains(d.Id))
                .ToListAsync();
            foreach (var d in directions)
                test.Directions.Add(d);
        }

        // === Работа с проектами ===
        await appDbContext.Entry(test).Collection(t => t.Projects).LoadAsync();
        test.Projects.Clear();
        if (projectIds.Length > 0)
        {
            var projects = await appDbContext.Projects
                .Where(p => projectIds.Contains(p.Id))
                .ToListAsync();
            foreach (var p in projects)
                test.Projects.Add(p);
        }
    }
    private async Task RefreshPublicationStatusesAsync()
    {
        var now = DateTimeOffset.UtcNow;

        // 1) Опубликовать всё, что должно стать публичным
        var publishCandidates = await appDbContext.Tests
            .AsNoTracking()
            .Where(t => !t.IsPublic && (t.PublishedAt != null || t.Deadline != null))
            .Select(t => new { t.Id, t.PublishedAt, t.Deadline })
            .ToListAsync();

        var toPublishIds = publishCandidates
            .Where(x => x.PublishedAt != null
                        && x.PublishedAt <= now
                        && (x.Deadline == null || x.Deadline > now))
            .Select(x => x.Id)
            .ToList();

        if (toPublishIds.Count > 0)
            await appDbContext.Tests
                .Where(t => toPublishIds.Contains(t.Id))
                .ExecuteUpdateAsync(s => s.SetProperty(t => t.IsPublic, true));

        // 2) Снять с публикации всё, что устарело или без даты
        var unpublishCandidates = await appDbContext.Tests
            .AsNoTracking()
            .Where(t => t.IsPublic)
            .Select(t => new { t.Id, t.PublishedAt, t.Deadline })
            .ToListAsync();

        var toUnpublishIds = unpublishCandidates
            .Where(x => x.PublishedAt == null
                        || (x.Deadline != null && x.Deadline <= now))
            .Select(x => x.Id)
            .ToList();

        if (toUnpublishIds.Count > 0)
            await appDbContext.Tests
                .Where(t => toUnpublishIds.Contains(t.Id))
                .ExecuteUpdateAsync(s => s.SetProperty(t => t.IsPublic, false));
    }
    public async Task<IEnumerable<object>> GetTestCountByTypeAsync()
    {
        return await appDbContext.Tests
            .AsNoTracking()
            .GroupBy(t => t.Type)
            .Select(g => new
            {
                Type = g.Key,
                Count = g.Count()
            })
            .ToListAsync();
    }

    public async Task<IEnumerable<object>> GetCourseStatsAsync()
    {
        return await appDbContext.Tests
            .AsNoTracking()
            .SelectMany(t => t.Courses.Select(c => new
            {
                Course = c.Name,
                t.DurationMinutes,
                t.PassingScore
            }))
            .GroupBy(x => x.Course)
            .Select(g => new
            {
                Course = g.Key,
                AvgDuration = g.Average(x => (double?)x.DurationMinutes) ?? 0,
                AvgPassingScore = g.Average(x => (double?)x.PassingScore) ?? 0
            })
            .ToListAsync();
    }

    // Шаг 5
    public async Task<IEnumerable<object>> GetDirectionAveragesAsync()
    {
        return await appDbContext.Tests
            .AsNoTracking()
            .SelectMany(t => t.Directions.Select(d => new
            {
                Direction = d.Name,
                t.DurationMinutes,
                t.PassingScore
            }))
            .GroupBy(x => x.Direction)
            .Select(g => new
            {
                Direction = g.Key,
                AvgPassingScore = g.Average(x => (double?)x.PassingScore) ?? 0,
                AvgDuration = g.Average(x => (double?)x.DurationMinutes) ?? 0
            })
            .OrderByDescending(x => x.AvgPassingScore)
            .ToListAsync();
    }

    // Шаг 6
    public async Task<IEnumerable<object>> GetTestTimelineByPublicAsync()
    {
        return await appDbContext.Tests
            .AsNoTracking()
            .Where(t => t.PublishedAt != default)
            .GroupBy(t => new
            {
                t.IsPublic,
                Year = t.PublishedAt.Year,
                Month = t.PublishedAt.Month
            })
            .Select(g => new
            {
                g.Key.IsPublic,
                g.Key.Year,
                g.Key.Month,
                Count = g.Count()
            })
            .OrderBy(x => x.Year)
            .ThenBy(x => x.Month)
            .ThenByDescending(x => x.IsPublic)
            .ToListAsync();
    }

    // Шаг 7
    public async Task<IEnumerable<object>> GetTopGroupsByTestCountAsync(int top = 10)
    {
        return await appDbContext.Tests
            .AsNoTracking()
            .SelectMany(t => t.Groups.Select(g => new
            {
                Group = g.Name,
                TestId = t.Id
            }))
            .GroupBy(x => x.Group)
            .Select(g => new
            {
                Group = g.Key,
                TestCount = g.Select(x => x.TestId).Distinct().Count()
            })
            .OrderByDescending(x => x.TestCount)
            .Take(top)
            .ToListAsync();
    }
    public async Task<TestDto?> GetByIdForStudent(int id, int studentId)
    {
        var test = await appDbContext.Tests
            .AsNoTracking()
            .Where(t => t.Id == id)
            .Where(t => t.IsPublic)
            .Where(t =>
                t.Students.Any(s => s.Id == studentId)
                || t.Groups.Any(g => g.Students.Any(s => s.Id == studentId))
                || t.Projects.Any(p => p.Groups.Any(g => g.Students.Any(s => s.Id == studentId)))
                || t.Courses.Any(c => c.Groups.Any(g => g.Students.Any(s => s.Id == studentId)))
            )
            .FirstOrDefaultAsync();

        if (test == null)
        {
            return null;
        }

        return mapper.Map<TestDto>(test);
    }
}