using System.Numerics;
using System.Reflection;
using LmsLinq;
using LmsLinq.Data;
using LmsLinq.Models;

Pure C# (.NET 10) in-memory LMS — practice LINQ against real-shaped data.
var db = LmsDb.CreateSeeded(seed: 42);


gpa > 2


 selectMany => allow projection
 source => studentProfile
 target => ernrollments

var names = db.DepartmentList
    .Where(d => d.Code == "CS")
    .SelectMany(d => d.Courses)
    .SelectMany(c => c.Sections)
    .Where(s => s.Term.TermCode == "2026-SPRING")
    .SelectMany(s => s.Instructors)
    .Select(t => t.Instructor.User.FirstName)
    .Distinct();


#region 1
var today = new DateTime(2026, 3, 15);

var inactiveStudents = db.StudentList
                      .Where(student => student.AdmissionDate.Year == 2025 &&
                            (student.User.LastLoginAtUtc == null ||
                            student.User.LastLoginAtUtc.Value <= today.AddDays(-30)))
                      .OrderBy(student => student.User.LastLoginAtUtc ?? DateTime.MinValue)
                      .ToList();


var inactiveStudentsQuery =
    from student in db.StudentList
    where student.AdmissionDate.Year == 2025
       && (student.User.LastLoginAtUtc == null ||
           student.User.LastLoginAtUtc <= today.AddDays(-30))
    orderby student.User.LastLoginAtUtc ?? DateTime.MinValue
    select student;

foreach (var student in inactiveStudentsQuery)
{
    var lastLogin = student.User.LastLoginAtUtc;

    Console.WriteLine(
       $"{student.StudentNumber} {student.User.FirstName} {student.User.LastName} last login: " +
       (lastLogin == null ? "never" : lastLogin.Value.ToString("yyyy-MM-dd")));
}

#endregion

#region 2
var Lessons = db.CourseList
                   .Where(course => course.Code == "CS101")
                   .SelectMany(course => course.Modules)
                   .OrderBy(module => module.SortOrder)
                   .First()
                   .Lessons
                   .OrderBy(lesson => lesson.SortOrder)
                   .Select(lesson => new
                   {
                       lesson.Title,
                       lesson.EstimatedMinutes
                   })
                   .ToList(); ;


var Lessons =
    from course in db.CourseList
    where course.Code == "CS101"
    from module in course.Modules
    where module.SortOrder == course.Modules.Min(module => module.SortOrder)
    from lesson in module.Lessons
    orderby lesson.SortOrder
    select new
    {
        lesson.Title,
        lesson.EstimatedMinutes
    };

int number = 1;

foreach (var lesson in Lessons)
{
    Console.WriteLine(
        $"{number} {lesson.Title}: {lesson.EstimatedMinutes ?? 0} min");

    number++;
}
Console.WriteLine(
    $"Total time: {Lessons.Sum(lesson => (int)(lesson.EstimatedMinutes ?? 0))} min");



#endregion

#region 3
TERM SECTION COURSE
var q = db.SectionList
                      .Where(section => section.Term.TermCode == "2026-SPRING" &&
                             section.Enrollments.Count == 0)
                      .Select(section => new
                                         {
                                             Section = "EMPTY-" + section.SectionCode,
                                             Course = section.Course.Title,
                                             Capacity = section.Capacity
                                         });



foreach (var item in q)
{
    Console.WriteLine($"{item.Section} {item.Course} (capacity {item.Capacity})");
}



#endregion

#region 4
var Seniors = db.InstructorList
              .Where(instructor => instructor.Department.Code == "SE")
              .OrderBy(instructor => instructor.HireDate)
              .Take(5)
              .Select(instructor => new
              {
                  instructor.HireDate,
                  Name = instructor.User.FirstName + " " + instructor.User.LastName,
                  Title = instructor.AcademicTitle
              });

foreach (var instructor in Seniors)
{
    Console.WriteLine($"{instructor.HireDate} {instructor.Name}, {instructor.Title}");
}
#endregion

#region 5
var q1 = db.StudentList
    .Where(student => student.StudentNumber == "S202500108")
    .SelectMany(student => student.Enrollments)
    .Where(enrollment => enrollment.Section.Term.TermCode == "2026-SPRING")
    .SelectMany(enrollment => enrollment.Section.MeetingSlots)
    .OrderBy(meeting => meeting.DayCode)
    .ThenBy(meeting => meeting.StartTime)
    .Select(meeting => new
    {
        Day = meeting.DayCode,
        Start = meeting.StartTime,
        End = meeting.EndTime,
        CourseCode = meeting.Section.Course.Code,
        CourseName = meeting.Section.Course.Title,
        Room = meeting.Section.Location
    });


foreach (var meeting in q1)
{
    Console.WriteLine($"{meeting.Day} {meeting.Start:HH:mm}-{meeting.End:HH:mm} {meeting.CourseCode} {meeting.CourseName} @ {meeting.Room}");
}
#endregion

#region 6
var today = new DateTime(2026, 3, 15);

var result = db.SectionInstructorList
    .Where(instructor =>
        instructor.Instructor.EmployeeNumber == "EMP-2015-1000" &&
        instructor.Section.Term.TermCode == "2026-SPRING")
    .Select(instructor => new
    {
        instructor.Section.SectionCode,

        Enrolled = instructor.Section.Enrollments
                                .Count(enrollment => enrollment.EnrollmentStatus.Code == "ENROLLED"),

        instructor.Section.Capacity,

        Fill = (double)instructor.Section.Enrollments
                                 .Count(enrollment => enrollment.EnrollmentStatus.Code == "ENROLLED")
            / instructor.Section.Capacity * 100,

        WaitlistSize = instructor.Section.Enrollments
            .Count(enrollment => enrollment.EnrollmentStatus.Code == "WAITLIST")
    })
    .OrderByDescending(section => section.Fill);

foreach (var section in result)
{
    Console.WriteLine(
        $"{section.SectionCode} {section.Enrolled}/{section.Capacity} " +
        $"({section.Fill:F0}%) waitlist {section.WaitlistSize}");
}


#endregion

#region 7
var paymentMethodReports = db.PaymentMethodList
           .Select(paymentMethod => new
           {
               Name = paymentMethod.Name,
               Total = paymentMethod.Payments.Sum(payment => payment.Amount),
               Largest = paymentMethod.Payments.Any() ?
                                            paymentMethod.Payments.Max(payment => payment.Amount) : 0

           })
           .OrderByDescending(paymentMethods => paymentMethods.Total);


foreach (var paymentMethodReport in paymentMethodReports)
{
    Console.WriteLine($"{paymentMethodReport.Name} {paymentMethodReport.Total:N0} EGP largest {paymentMethodReport.Largest:N0}");
}


#endregion

#region 8
var result = db.InstructorList
            .Where(instructort => !instructort.SectionAssignments
            .Any(assignment => assignment.Section.Term.TermCode == "2026-SPRING"))
            .Select(instructort => new
            {
                instructort.Department.Code,
                Name = instructort.User.FirstName + " " + instructort.User.LastName,
                instructort.AcademicTitle
            });

foreach (var instructor in result)
{
    Console.WriteLine($"{instructor.Code} {instructor.Name} ({instructor.AcademicTitle})");
}
#endregion

#region 9
var searchText = "data";

var searchResults = db.CourseList
                   .Where(course => course.Title.Contains(searchText, StringComparison.OrdinalIgnoreCase))
                   .Select(course => (object)course)

                    .Concat(db.ProgramList
                    .Where(program => program.Name.Contains(searchText, StringComparison.OrdinalIgnoreCase))
                    .Select(program => (object)program))

                    .Concat(db.DepartmentList
                    .Where(department => department.Name.Contains(searchText, StringComparison.OrdinalIgnoreCase))
                    .Select(department => (object)department));

Console.WriteLine($"{searchResults.Count()} results; Courses tab:");

var courses = searchResults.OfType<Course>();

foreach (var course in courses)
{
    Console.WriteLine($"{course.Code} {course.Title}");
}

#endregion

#region 10
var waitlistStudents = db.SectionList
                       .Where(section => section.Term.TermCode == "2026-SPRING"
                          && section.Capacity > section.Enrollments.Count(enrollment => enrollment.EnrollmentStatus.Code == "Enrolled")
                          && section.Enrollments.Any(enrollment => enrollment.EnrollmentStatus.Code == "WAITLIST"))
                        .Select(section => new
                        {
                            SectionCode = section.SectionCode,
                            NextStudent = section.Enrollments
                               .Where(enrollment => enrollment.EnrollmentStatus.Code == "WAITLIST")
                               .OrderBy(enrollment => enrollment.WaitlistPosition)
                               .First()

                        });

foreach (var section in waitlistStudents)
{
    Console.WriteLine(
        $"{section.SectionCode}: promote {section.NextStudent.Student.StudentNumber} (waitlist #{section.NextStudent.WaitlistPosition})");
}
#endregion

#region 11
var res = db.SectionList
          .Where(section => section.SectionCode == "CS101-T6-S1")
          .SelectMany(section => section.Enrollments
          .Where(enrollment => enrollment.EnrollmentStatus.Code == "ENROLLED"))
          .OrderBy(enrollment => enrollment.Student.User.LastName)
          .ThenBy(enrollment => enrollment.Student.User.FirstName)
          .Skip(10)
          .Take(10);

foreach (var enrollment in res)
{
    Console.WriteLine(
          $"{enrollment.Student.User.LastName}, {enrollment.Student.User.FirstName}");
}
#endregion

#region 12
var invoice = db.InvoiceList
              .Where(invoice => invoice.InvoiceNumber == "INV-2026-SPRING-S202100014")
             .SelectMany(invoice => invoice.Items, (invoice, item) => new
             {
                 item.Description,
                 LineAmount = item.LineAmount ?? 0,
                 invoice.TotalAmount,
                 invoice.PaidAmount,
                 Remaining = invoice.TotalAmount - invoice.PaidAmount

             }).ToList();

foreach (var item in invoice)
{
    Console.WriteLine($"{item.Description} {item.LineAmount}");
}

if (invoice.Any())
{
    Console.WriteLine($"Total {invoice.First().TotalAmount}");
    Console.WriteLine($"Paid {invoice.First().PaidAmount}");
    Console.WriteLine($"Remaining {invoice.First().Remaining}");
}
#endregion

#region 13
var emails = db.StudentList
              .Where(student => student.Invoices.Any(invoice => invoice.TotalAmount > invoice.PaidAmount))
              .Select(student => student.User.Email)
              .Distinct()
              .OrderBy(email => email)
              .ToList();

for (int i = 0; i < emails.Count; i += 100)
{
    var batch = emails.Skip(i).Take(100).ToList();

    Console.WriteLine($"batch of {batch.Count}: {batch.First()} .. {batch.Last()}");
}


#endregion

#region 14
var result = db.StudentList
    .Where(student => student.StudentNumber == "S202400059")
    .SelectMany(student => student.Memberships)
    .Where(membership => membership.IsActive)
    .SelectMany(membership => membership.Program.ProgramCourses
        .Select(programCourse => new
        {
            membership.Student,
            membership.Program,
            programCourse.Course
        }))
   .Where(studentCourse =>
    !studentCourse.Student.Enrollments.Any(enrollment =>
        enrollment.Section.Course.Id == studentCourse.Course.Id &&
        enrollment.FinalScore >= studentCourse.Course.PassingScore)
    &&
    !studentCourse.Course.Prerequisites.Any(prerequisite =>
        !studentCourse.Student.Enrollments.Any(enrollment =>
            enrollment.Section.Course.Id == prerequisite.PrerequisiteCourseId &&
            enrollment.FinalScore >= prerequisite.MinimumGradePercent)))
   .ToList();

var passedCourses = result.First().Student.Enrollments.Count(enrollment =>
    enrollment.FinalScore >= enrollment.Section.Course.PassingScore);

Console.WriteLine($"{result.First().Program.Code}, passed {passedCourses} courses");

foreach (var studentCourse in result)
{
    Console.WriteLine(studentCourse.Course.Code);
}

#endregion

#region 15
var Res = db.StudentList
          .Where(student => student.CurrentGpa < 2.0m)
          .SelectMany(student => student.Enrollments)
          .Where(enrollment =>
                  enrollment.Section.Term.TermCode == "2026-SPRING"
          && enrollment.AttendanceRecords.Any(attendance =>
                  !attendance.AttendanceStatus.CountsAsPresent))
          .Select(enrollment => new
          {
              enrollment.Student.StudentNumber,
              enrollment.Student.CurrentGpa,
              enrollment.Section.Course.Code
          });

foreach (var item in Res)
{
    Console.WriteLine($"{item.StudentNumber} {item.CurrentGpa:F2} {item.Code}");
}
#endregion

#region 16
var perfectAttendance = db.EnrollmentList
                        .Where(enrollment => enrollment.Section.Term.TermCode == "2025-SPRING"
                        && enrollment.AttendanceRecords.All(attendance => attendance.MinutesLate == 0)
                        && enrollment.Section.AttendanceSessions.Any()
                        && enrollment.Section.AttendanceSessions.All(session =>
                           enrollment.AttendanceRecords.Any(attendance =>
                           attendance.AttendanceSessionId == session.Id &&
                           attendance.AttendanceStatus.CountsAsPresent)))
                        .Select(enrollment => new
                        {
                            StudentNumber = enrollment.Student.StudentNumber,
                            CourseCode = enrollment.Section.Course.Code,
                            SessionsCount = enrollment.Section.AttendanceSessions.Count
                        });

foreach (var item in perfectAttendance)
{
    Console.WriteLine($"{item.StudentNumber} {item.CourseCode} ({item.SessionsCount} sessions)");
}

#endregion

#region 17
var studentsAtRisk = db.StudentList
                   .Where(student => student.CurrentGpa < 2.0m
                   && student.Enrollments.Any(enrollment => enrollment.EnrollmentStatus.Code == "ENROLLED")
                   && student.Invoices.Any(invoice => invoice.TotalAmount > invoice.PaidAmount))
                   .Select(student => new
                   {
                       student.StudentNumber,
                       student.CurrentGpa,
                       Debt = student.Invoices
                             .Where(invoice => invoice.TotalAmount > invoice.PaidAmount)
                            .Sum(invoice => invoice.TotalAmount - invoice.PaidAmount)
                   })
                .OrderBy(student => student.CurrentGpa)
                .ThenByDescending(student => student.Debt);

foreach (var student in studentsAtRisk)
{
    Console.WriteLine($"{student.StudentNumber} GPA {student.CurrentGpa:F2} owes {student.Debt:F1}");
}
#endregion

#region 18
var hardestCourses = db.SectionList
                     .Where(section => section.Term.TermCode == "2025-SPRING")
                     .SelectMany(section => section.Enrollments)
                     .Where(enrollment => enrollment.FinalScore.HasValue)
                     .GroupBy(enrollment => enrollment.Section.Course.Code)
                     .Select(group => new
                     {
                         Code = group.Key,
                         Average = group.Average(enrollment => enrollment.FinalScore.Value),
                         Min = group.Min(enrollment => enrollment.FinalScore.Value),
                         Max = group.Max(enrollment => enrollment.FinalScore.Value)
                     }).OrderBy(course => course.Average)
                     .Take(5);

foreach (var course in hardestCourses)
{
    Console.WriteLine(
$"{course.Code} avg {course.Average:F2} min {course.Min:F2} max {course.Max:F2}");
}

#endregion

#region 19
var q = db.StudentList
        .Where(student => student.StudentNumber == "S202300178")
        .Select(student => new
        {
            LastTerm = student.Enrollments
                       .OrderByDescending(enrollment => enrollment.Section.Term.EndDate)
                       .Select(enrollment => enrollment.Section.Term.TermCode)
                       .FirstOrDefault(),

            Courses = student.Enrollments
                         .Where(enrollment => enrollment.FinalGrade != null)
                         .Select(enrollment => new
                         {
                             Term = enrollment.Section.Term.TermCode,
                             enrollment.Section.Course.Code,
                             enrollment.FinalGrade,
                             creditHours = enrollment.Section.Course.CreditHours,

                         }),

            CreditsEarned = student.Enrollments
                           .Where(enrollment =>
                           enrollment.FinalScore.HasValue &&
                           enrollment.FinalScore.Value >= enrollment.Section.Course.PassingScore)
                          .Sum(enrollment => enrollment.Section.Course.CreditHours)
        });

foreach (var student in q)
{
    foreach (var course in student.Courses
             .OrderBy(course => course.Term)
             .ThenBy(course => course.Code))
    {
        Console.WriteLine(
            $"{course.Term} {course.Code} {course.FinalGrade} {course.creditHours}h");
    }

}
#endregion

#region 20
var result3 = db.CourseList
             .Where(course => course.Sections
             .Where(section => section.Term.TermCode == "2026-SPRING")
             .All(section => section.Enrollments.Count(enrollment =>
                enrollment.EnrollmentStatus.Code == "ENROLLED") >= section.Capacity * 0.8))

             .Where(course => course.Sections
            .Any(section => section.Term.TermCode == "2026-SPRING" &&
            section.Enrollments.Any(enrollment =>
            enrollment.EnrollmentStatus.Code == "WAITLIST")))
             .Select(course => new
             {
                 CourseCode = course.Code,

                 SectionsCount = course.Sections.Count(section =>
                     section.Term.TermCode == "2026-SPRING")
             });

foreach (var course in result3)
{
    Console.WriteLine($"{course.CourseCode}: {course.SectionsCount} sections");
}

#endregion
