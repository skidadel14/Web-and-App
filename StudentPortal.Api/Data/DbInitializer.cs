using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StudentPortal.Api.Models.Entities;

namespace StudentPortal.Api.Data;

public static class DbInitializer
{
    public static async Task SeedAsync(AppDbContext db, IServiceProvider? sp = null)
    {
        // 1. Seed Grade Scales
        if (!await db.GradeScales.AnyAsync())
        {
            var scales = new List<GradeScale>
            {
                new() { Id = Guid.NewGuid(), Letter = "A+", MinPercent = 97f, MaxPercent = 100f, GpaPoints = 4.0000f, CountsTowardGpa = true },
                new() { Id = Guid.NewGuid(), Letter = "A", MinPercent = 93f, MaxPercent = 96f, GpaPoints = 3.8333f, CountsTowardGpa = true },
                new() { Id = Guid.NewGuid(), Letter = "A-", MinPercent = 89f, MaxPercent = 92f, GpaPoints = 3.6667f, CountsTowardGpa = true },
                new() { Id = Guid.NewGuid(), Letter = "B+", MinPercent = 84f, MaxPercent = 88f, GpaPoints = 3.3333f, CountsTowardGpa = true },
                new() { Id = Guid.NewGuid(), Letter = "B", MinPercent = 80f, MaxPercent = 83f, GpaPoints = 3.0000f, CountsTowardGpa = true },
                new() { Id = Guid.NewGuid(), Letter = "B-", MinPercent = 76f, MaxPercent = 79f, GpaPoints = 2.6667f, CountsTowardGpa = true },
                new() { Id = Guid.NewGuid(), Letter = "C+", MinPercent = 73f, MaxPercent = 75f, GpaPoints = 2.3333f, CountsTowardGpa = true },
                new() { Id = Guid.NewGuid(), Letter = "C", MinPercent = 70f, MaxPercent = 72f, GpaPoints = 2.0000f, CountsTowardGpa = true },
                new() { Id = Guid.NewGuid(), Letter = "C-", MinPercent = 67f, MaxPercent = 69f, GpaPoints = 1.6667f, CountsTowardGpa = true },
                new() { Id = Guid.NewGuid(), Letter = "D+", MinPercent = 64f, MaxPercent = 66f, GpaPoints = 1.3333f, CountsTowardGpa = true },
                new() { Id = Guid.NewGuid(), Letter = "D", MinPercent = 60f, MaxPercent = 63f, GpaPoints = 1.0000f, CountsTowardGpa = true },
                new() { Id = Guid.NewGuid(), Letter = "F", MinPercent = 0f, MaxPercent = 59f, GpaPoints = 0.0000f, CountsTowardGpa = true },
                new() { Id = Guid.NewGuid(), Letter = "U", MinPercent = null, MaxPercent = null, GpaPoints = null, CountsTowardGpa = false },
                new() { Id = Guid.NewGuid(), Letter = "P", MinPercent = null, MaxPercent = null, GpaPoints = null, CountsTowardGpa = false },
                new() { Id = Guid.NewGuid(), Letter = "W", MinPercent = null, MaxPercent = null, GpaPoints = null, CountsTowardGpa = false },
                new() { Id = Guid.NewGuid(), Letter = "I", MinPercent = null, MaxPercent = null, GpaPoints = null, CountsTowardGpa = false }
            };

            await db.GradeScales.AddRangeAsync(scales);
            await db.SaveChangesAsync();
        }

        // 2. Seed Default Grading Policy (CourseId = null)
        var defaultPolicyExists = await db.GradingPolicies.AnyAsync(gp => gp.CourseId == null);
        if (!defaultPolicyExists)
        {
            var defaultPolicy = new GradingPolicy
            {
                Id = Guid.NewGuid(),
                CourseId = null,
                Week7Weight = 0.30f,
                Week12Weight = 0.20f,
                PrefinalWeight = 0.10f,
                FinalWeight = 0.40f
            };

            await db.GradingPolicies.AddAsync(defaultPolicy);
            await db.SaveChangesAsync();
        }

        // Ensure existing courses are active (since SQLite defaultValue for added bool column is false)
        var inactiveCourses = await db.Courses.Where(c => !c.IsActive).ToListAsync();
        if (inactiveCourses.Any())
        {
            foreach (var course in inactiveCourses)
            {
                course.IsActive = true;
            }
            await db.SaveChangesAsync();
        }

        // 3. Seed Department
        var dept = await db.Departments.FirstOrDefaultAsync(d => d.Name == "Computer Engineering");
        if (dept == null)
        {
            dept = new Department { Id = Guid.NewGuid(), Name = "Computer Engineering" };
            await db.Departments.AddAsync(dept);
            await db.SaveChangesAsync();
        }

        // 4. Seed Semester
        var semester = await db.Semesters.FirstOrDefaultAsync(s => s.Name == "Fall 2025/2026");
        if (semester == null)
        {
            semester = new Semester
            {
                Id = Guid.NewGuid(),
                Name = "Fall 2025/2026",
                StartDate = new DateTime(2025, 9, 1, 0, 0, 0, DateTimeKind.Utc),
                EndDate = new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc),
                IsCurrent = true
            };
            await db.Semesters.AddAsync(semester);
            await db.SaveChangesAsync();
        }

        // 5. Seed RegistrationPeriod
        var regPeriodExists = await db.RegistrationPeriods.AnyAsync(rp => rp.SemesterId == semester.Id);
        if (!regPeriodExists)
        {
            var regPeriod = new RegistrationPeriod
            {
                Id = Guid.NewGuid(),
                SemesterId = semester.Id,
                StartDate = new DateTime(2025, 8, 1, 0, 0, 0, DateTimeKind.Utc),
                EndDate = new DateTime(2025, 9, 15, 0, 0, 0, DateTimeKind.Utc),
                IsOpen = true
            };
            await db.RegistrationPeriods.AddAsync(regPeriod);
            await db.SaveChangesAsync();
        }

        // 6. Seed Courses (if not already seeded)
        var course1 = await db.Courses.FirstOrDefaultAsync(c => c.Code == "CS101");
        if (course1 == null)
        {
            course1 = new Course { Id = Guid.NewGuid(), Code = "CS101", Name = "Introduction to Computer Science", CreditHours = 3, DepartmentId = dept.Id, SemesterNumber = 1, IsActive = true };
            await db.Courses.AddAsync(course1);
        }

        var course2 = await db.Courses.FirstOrDefaultAsync(c => c.Code == "CS102");
        if (course2 == null)
        {
            course2 = new Course { Id = Guid.NewGuid(), Code = "CS102", Name = "Data Structures & Algorithms", CreditHours = 4, DepartmentId = dept.Id, SemesterNumber = 2, IsActive = true };
            await db.Courses.AddAsync(course2);
        }
        await db.SaveChangesAsync();

        // 7. Seed Instructors
        var instructorKey1 = await ProvisionOrFallbackKeycloakUserAsync("instructor1@aast.edu", "Instructor One", "instructor", sp);
        var instructor1 = await db.Instructors.FirstOrDefaultAsync(i => i.KeycloakId == instructorKey1);
        if (instructor1 == null)
        {
            instructor1 = new Instructor { Id = Guid.NewGuid(), KeycloakId = instructorKey1, FullName = "Instructor One", DepartmentId = dept.Id };
            await db.Instructors.AddAsync(instructor1);
        }

        var instructorKey2 = await ProvisionOrFallbackKeycloakUserAsync("instructor2@aast.edu", "Instructor Two", "instructor", sp);
        var instructor2 = await db.Instructors.FirstOrDefaultAsync(i => i.KeycloakId == instructorKey2);
        if (instructor2 == null)
        {
            instructor2 = new Instructor { Id = Guid.NewGuid(), KeycloakId = instructorKey2, FullName = "Instructor Two", DepartmentId = dept.Id };
            await db.Instructors.AddAsync(instructor2);
        }
        await db.SaveChangesAsync();

        // 8. Seed 5 Demo Students
        var studentIds = new List<Guid>();
        for (int i = 1; i <= 5; i++)
        {
            var studentNumber = $"1910400{i}";
            var email = $"student{i}@aast.edu";
            var fullName = $"Student {i}";
            
            var keycloakId = await ProvisionOrFallbackKeycloakUserAsync(email, fullName, "student", sp);
            var student = await db.Students.FirstOrDefaultAsync(s => s.StudentNumber == studentNumber);
            if (student == null)
            {
                student = new Student
                {
                    Id = Guid.NewGuid(),
                    KeycloakId = keycloakId,
                    StudentNumber = studentNumber,
                    FullName = fullName,
                    DateOfBirth = new DateOnly(2001, 1, i),
                    Phone = $"0100000000{i}",
                    Address = $"Cairo, Egypt, Street {i}",
                    DepartmentId = dept.Id,
                    YearLevel = 1
                };
                await db.Students.AddAsync(student);
            }
            await db.SaveChangesAsync();
            studentIds.Add(student.Id);
        }

        // 9. Seed 4 Demo Sections
        var schedule1 = "[{\"day\":\"Sun\",\"startTime\":\"10:00\",\"endTime\":\"11:30\",\"room\":\"C201\"},{\"day\":\"Tue\",\"startTime\":\"10:00\",\"endTime\":\"11:30\",\"room\":\"C201\"}]";
        var schedule2 = "[{\"day\":\"Mon\",\"startTime\":\"12:30\",\"endTime\":\"14:00\",\"room\":\"C302\"},{\"day\":\"Wed\",\"startTime\":\"12:30\",\"endTime\":\"14:00\",\"room\":\"C302\"}]";
        
        var sections = await db.Sections.Where(s => s.SemesterId == semester.Id).ToListAsync();
        if (sections.Count < 4)
        {
            var newSections = new List<Section>
            {
                new() { Id = Guid.NewGuid(), CourseId = course1.Id, InstructorId = instructor1.Id, SemesterId = semester.Id, ScheduleJson = schedule1, Capacity = 30, IsActive = true },
                new() { Id = Guid.NewGuid(), CourseId = course2.Id, InstructorId = instructor1.Id, SemesterId = semester.Id, ScheduleJson = schedule2, Capacity = 30, IsActive = true },
                new() { Id = Guid.NewGuid(), CourseId = course1.Id, InstructorId = instructor2.Id, SemesterId = semester.Id, ScheduleJson = schedule1, Capacity = 30, IsActive = true },
                new() { Id = Guid.NewGuid(), CourseId = course2.Id, InstructorId = instructor2.Id, SemesterId = semester.Id, ScheduleJson = schedule2, Capacity = 30, IsActive = true }
            };

            await db.Sections.AddRangeAsync(newSections);
            await db.SaveChangesAsync();
            sections = await db.Sections.Where(s => s.SemesterId == semester.Id).ToListAsync();
        }

        // 10. Enroll all 5 students in Section 1 and Section 2
        var section1 = sections[0];
        var section2 = sections[1];

        foreach (var studentId in studentIds)
        {
            var enrollExists1 = await db.Enrollments.AnyAsync(e => e.StudentId == studentId && e.SectionId == section1.Id);
            if (!enrollExists1)
            {
                var enroll = new Enrollment { Id = Guid.NewGuid(), StudentId = studentId, SectionId = section1.Id, WarningSent = false };
                await db.Enrollments.AddAsync(enroll);
            }

            var enrollExists2 = await db.Enrollments.AnyAsync(e => e.StudentId == studentId && e.SectionId == section2.Id);
            if (!enrollExists2)
            {
                var enroll = new Enrollment { Id = Guid.NewGuid(), StudentId = studentId, SectionId = section2.Id, WarningSent = false };
                await db.Enrollments.AddAsync(enroll);
            }
        }
        await db.SaveChangesAsync();

        // 11. Seed past Attendance Sessions and Records for Section 1 and Section 2
        var enrolledSections = new[] { section1, section2 };
        foreach (var sec in enrolledSections)
        {
            var sessions = await db.AttendanceSessions.Where(s => s.SectionId == sec.Id).ToListAsync();
            if (sessions.Count < 3)
            {
                var enrollments = await db.Enrollments.Where(e => e.SectionId == sec.Id).ToListAsync();
                for (int sessionIndex = 1; sessionIndex <= 3; sessionIndex++)
                {
                    var startTime = DateTime.UtcNow.AddDays(-sessionIndex);
                    var session = new AttendanceSession
                    {
                        Id = Guid.NewGuid(),
                        SectionId = sec.Id,
                        InstructorId = sec.InstructorId,
                        StartTime = startTime,
                        EndTime = startTime.AddMinutes(90),
                        Method = "pin",
                        CurrentCode = "123456",
                        CodeExpiresAt = startTime.AddMinutes(90),
                        Lat = 30.0818,
                        Lng = 31.3235,
                        RadiusMeters = 50
                    };
                    await db.AttendanceSessions.AddAsync(session);
                    await db.SaveChangesAsync();

                    // Create attendance records
                    foreach (var enroll in enrollments)
                    {
                        // Alternate present/absent status for demo data
                        var status = (enroll.StudentId.GetHashCode() + sessionIndex) % 3 == 0 ? "absent" : "present";
                        var record = new AttendanceRecord
                        {
                            Id = Guid.NewGuid(),
                            SessionId = session.Id,
                            StudentId = enroll.StudentId,
                            CheckedInAt = startTime.AddMinutes(10),
                            Status = status
                        };
                        await db.AttendanceRecords.AddAsync(record);
                    }
                    await db.SaveChangesAsync();
                }
            }
        }

        // 12. Seed 1 published Result per enrollment
        var allEnrollments = await db.Enrollments
            .Include(e => e.Section)
            .ToListAsync();

        foreach (var enroll in allEnrollments)
        {
            var resultExists = await db.Results.AnyAsync(r => r.EnrollmentId == enroll.Id);
            if (!resultExists)
            {
                var result = new Result
                {
                    Id = Guid.NewGuid(),
                    EnrollmentId = enroll.Id,
                    Week7Score = 88f,
                    Week12Score = 90f,
                    PrefinalScore = 85f,
                    FinalScore = 92f,
                    TotalScore = 89.9f,
                    LetterGrade = "A-",
                    Published = true,
                    IsManualOverride = false
                };
                await db.Results.AddAsync(result);
            }
        }
        await db.SaveChangesAsync();
    }

    private static async Task<string> ProvisionOrFallbackKeycloakUserAsync(
        string email, string fullName, string roleName, IServiceProvider? sp)
    {
        try
        {
            if (sp == null)
            {
                return Guid.NewGuid().ToString();
            }

            var config = sp.GetService<IConfiguration>();
            var httpClientFactory = sp.GetService<IHttpClientFactory>();

            if (config == null || httpClientFactory == null)
            {
                return Guid.NewGuid().ToString();
            }

            var tokenUrl = config["Keycloak:AdminApi:TokenUrl"];
            var baseUrl = config["Keycloak:AdminApi:BaseUrl"];
            var clientId = config["Keycloak:AdminApi:ClientId"] ?? "admin-cli";
            var clientSecret = config["Keycloak:AdminApi:ClientSecret"];

            if (string.IsNullOrEmpty(tokenUrl) || string.IsNullOrEmpty(baseUrl))
            {
                return Guid.NewGuid().ToString();
            }

            var client = httpClientFactory.CreateClient();
            var nvc = new List<KeyValuePair<string, string>>
            {
                new("grant_type", "client_credentials"),
                new("client_id", clientId)
            };
            if (!string.IsNullOrEmpty(clientSecret))
            {
                nvc.Add(new("client_secret", clientSecret));
            }

            var req = new HttpRequestMessage(HttpMethod.Post, tokenUrl) { Content = new FormUrlEncodedContent(nvc) };
            var res = await client.SendAsync(req);
            if (!res.IsSuccessStatusCode)
            {
                return Guid.NewGuid().ToString();
            }

            var json = await res.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(json);
            var token = doc.RootElement.GetProperty("access_token").GetString();
            if (string.IsNullOrEmpty(token)) return Guid.NewGuid().ToString();

            // Check if user already exists
            var getUserUrl = $"{baseUrl}/admin/realms/student-portal/users?email={Uri.EscapeDataString(email)}";
            var getReq = new HttpRequestMessage(HttpMethod.Get, getUserUrl);
            getReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            var getRes = await client.SendAsync(getReq);
            if (getRes.IsSuccessStatusCode)
            {
                var getJson = await getRes.Content.ReadAsStringAsync();
                using var getDoc = JsonDocument.Parse(getJson);
                if (getDoc.RootElement.ValueKind == JsonValueKind.Array && getDoc.RootElement.GetArrayLength() > 0)
                {
                    return getDoc.RootElement[0].GetProperty("id").GetString() ?? Guid.NewGuid().ToString();
                }
            }

            // Create user
            var createUserUrl = $"{baseUrl}/admin/realms/student-portal/users";
            var keycloakUser = new
            {
                username = email,
                email = email,
                firstName = fullName,
                enabled = true,
                emailVerified = true,
                credentials = new[]
                {
                    new { type = "password", value = "TempPassword123!", temporary = true }
                },
                requiredActions = new[] { "UPDATE_PASSWORD" }
            };

            var postReq = new HttpRequestMessage(HttpMethod.Post, createUserUrl)
            {
                Content = new StringContent(JsonSerializer.Serialize(keycloakUser), System.Text.Encoding.UTF8, "application/json")
            };
            postReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            var postRes = await client.SendAsync(postReq);

            string? keycloakId = null;
            if (postRes.StatusCode == HttpStatusCode.Created)
            {
                var location = postRes.Headers.Location;
                keycloakId = location?.Segments.LastOrDefault()?.TrimEnd('/');
            }
            else if (postRes.StatusCode == HttpStatusCode.Conflict)
            {
                var fallbackRes = await client.SendAsync(new HttpRequestMessage(HttpMethod.Get, getUserUrl) { Headers = { Authorization = new AuthenticationHeaderValue("Bearer", token) } });
                if (fallbackRes.IsSuccessStatusCode)
                {
                    var fallbackJson = await fallbackRes.Content.ReadAsStringAsync();
                    using var fallbackDoc = JsonDocument.Parse(fallbackJson);
                    if (fallbackDoc.RootElement.ValueKind == JsonValueKind.Array && fallbackDoc.RootElement.GetArrayLength() > 0)
                    {
                        keycloakId = fallbackDoc.RootElement[0].GetProperty("id").GetString();
                    }
                }
            }

            if (string.IsNullOrEmpty(keycloakId))
            {
                return Guid.NewGuid().ToString();
            }

            // Fetch role representation
            var getRoleUrl = $"{baseUrl}/admin/realms/student-portal/roles/{roleName}";
            var roleReq = new HttpRequestMessage(HttpMethod.Get, getRoleUrl) { Headers = { Authorization = new AuthenticationHeaderValue("Bearer", token) } };
            var roleRes = await client.SendAsync(roleReq);
            if (roleRes.IsSuccessStatusCode)
            {
                var roleJson = await roleRes.Content.ReadAsStringAsync();
                using var roleDoc = JsonDocument.Parse(roleJson);

                // Assign role
                var assignRoleUrl = $"{baseUrl}/admin/realms/student-portal/users/{keycloakId}/role-mappings/realm";
                var roleArray = new[] { roleDoc.RootElement.Clone() };
                var assignReq = new HttpRequestMessage(HttpMethod.Post, assignRoleUrl)
                {
                    Content = new StringContent(JsonSerializer.Serialize(roleArray), System.Text.Encoding.UTF8, "application/json"),
                    Headers = { Authorization = new AuthenticationHeaderValue("Bearer", token) }
                };
                await client.SendAsync(assignReq);
            }

            return keycloakId;
        }
        catch
        {
            return Guid.NewGuid().ToString();
        }
    }
}
