-- Azure SQL Compatible Script

-- =========================================================================
-- TABLES (20 Tables)
-- =========================================================================

CREATE TABLE Departments (DepartmentID INT IDENTITY(1,1) PRIMARY KEY, Name NVARCHAR(100) NOT NULL);

CREATE TABLE Faculty (FacultyID INT IDENTITY(1,1) PRIMARY KEY, DepartmentID INT FOREIGN KEY REFERENCES Departments(DepartmentID), Name NVARCHAR(100) NOT NULL, Email NVARCHAR(100) UNIQUE NOT NULL);

CREATE TABLE Students (StudentID INT IDENTITY(1,1) PRIMARY KEY, DepartmentID INT FOREIGN KEY REFERENCES Departments(DepartmentID), Name NVARCHAR(100) NOT NULL, Email NVARCHAR(100) UNIQUE NOT NULL, Balance DECIMAL(18,2) DEFAULT 0);

CREATE TABLE Courses (CourseID INT IDENTITY(1,1) PRIMARY KEY, DepartmentID INT FOREIGN KEY REFERENCES Departments(DepartmentID), Name NVARCHAR(100) NOT NULL, Credits INT NOT NULL);

CREATE TABLE Prerequisites (CourseID INT FOREIGN KEY REFERENCES Courses(CourseID), PrerequisiteCourseID INT FOREIGN KEY REFERENCES Courses(CourseID), PRIMARY KEY (CourseID, PrerequisiteCourseID));

CREATE TABLE Semesters (SemesterID INT IDENTITY(1,1) PRIMARY KEY, Name NVARCHAR(50) NOT NULL, StartDate DATE NOT NULL, EndDate DATE NOT NULL);

CREATE TABLE Sections (SectionID INT IDENTITY(1,1) PRIMARY KEY, CourseID INT FOREIGN KEY REFERENCES Courses(CourseID), SemesterID INT FOREIGN KEY REFERENCES Semesters(SemesterID), FacultyID INT FOREIGN KEY REFERENCES Faculty(FacultyID), SeatCount INT DEFAULT 0, MaxSeats INT NOT NULL);

CREATE TABLE Enrollments (EnrollmentID INT IDENTITY(1,1) PRIMARY KEY, StudentID INT FOREIGN KEY REFERENCES Students(StudentID), SectionID INT FOREIGN KEY REFERENCES Sections(SectionID), EnrollmentDate DATETIME DEFAULT GETDATE(), CONSTRAINT UQ_Enrollment UNIQUE (StudentID, SectionID));

CREATE TABLE Grades (GradeID INT IDENTITY(1,1) PRIMARY KEY, EnrollmentID INT FOREIGN KEY REFERENCES Enrollments(EnrollmentID), StudentID INT FOREIGN KEY REFERENCES Students(StudentID), Marks DECIMAL(5,2), LetterGrade VARCHAR(2));

CREATE TABLE Fees (FeeID INT IDENTITY(1,1) PRIMARY KEY, StudentID INT FOREIGN KEY REFERENCES Students(StudentID), SemesterID INT FOREIGN KEY REFERENCES Semesters(SemesterID), Amount DECIMAL(18,2) NOT NULL, DueDate DATE NOT NULL, IsPaid BIT DEFAULT 0);

CREATE TABLE Payments (PaymentID INT IDENTITY(1,1) PRIMARY KEY, FeeID INT FOREIGN KEY REFERENCES Fees(FeeID), Amount DECIMAL(18,2) NOT NULL, PaymentDate DATETIME DEFAULT GETDATE());

CREATE TABLE AuditLog (LogID INT IDENTITY(1,1) PRIMARY KEY, TableName NVARCHAR(50), RecordID INT, OldValue NVARCHAR(MAX), NewValue NVARCHAR(MAX), ChangedAt DATETIME DEFAULT GETDATE());

CREATE TABLE LibraryItems (ItemID INT IDENTITY(1,1) PRIMARY KEY, Title NVARCHAR(200) NOT NULL, ItemType NVARCHAR(50), TotalCopies INT DEFAULT 1, AvailableCopies INT DEFAULT 1);

CREATE TABLE Borrowings (BorrowID INT IDENTITY(1,1) PRIMARY KEY, StudentID INT FOREIGN KEY REFERENCES Students(StudentID), ItemID INT FOREIGN KEY REFERENCES LibraryItems(ItemID), BorrowDate DATETIME DEFAULT GETDATE(), DueDate DATE, ReturnDate DATETIME NULL, IsReturned BIT DEFAULT 0);

CREATE TABLE Hostels (HostelID INT IDENTITY(1,1) PRIMARY KEY, Name NVARCHAR(100) NOT NULL, TotalRooms INT NOT NULL);

CREATE TABLE HostelRooms (RoomID INT IDENTITY(1,1) PRIMARY KEY, HostelID INT FOREIGN KEY REFERENCES Hostels(HostelID), RoomNumber NVARCHAR(20) NOT NULL, Capacity INT, Occupancy INT DEFAULT 0);

CREATE TABLE RoomAllocations (AllocationID INT IDENTITY(1,1) PRIMARY KEY, StudentID INT FOREIGN KEY REFERENCES Students(StudentID), RoomID INT FOREIGN KEY REFERENCES HostelRooms(RoomID), AllocationDate DATETIME DEFAULT GETDATE());

CREATE TABLE Attendance (AttendanceID INT IDENTITY(1,1) PRIMARY KEY, EnrollmentID INT FOREIGN KEY REFERENCES Enrollments(EnrollmentID), ClassDate DATE NOT NULL, IsPresent BIT DEFAULT 0);

CREATE TABLE Users (UserID INT IDENTITY(1,1) PRIMARY KEY, Username NVARCHAR(50) UNIQUE NOT NULL, PasswordHash NVARCHAR(256) NOT NULL, Role NVARCHAR(20) NOT NULL);

CREATE TABLE Exams (ExamID INT IDENTITY(1,1) PRIMARY KEY, SectionID INT FOREIGN KEY REFERENCES Sections(SectionID), ExamDate DATE, MaxMarks DECIMAL(5,2));
GO

-- =========================================================================
-- USER-DEFINED FUNCTIONS - 5
-- =========================================================================

CREATE FUNCTION fn_GetLetterGrade (@Marks DECIMAL(5,2)) RETURNS VARCHAR(2) AS BEGIN
    RETURN CASE WHEN @Marks >= 90 THEN 'A+' WHEN @Marks >= 85 THEN 'A' WHEN @Marks >= 80 THEN 'A-'
    WHEN @Marks >= 75 THEN 'B+' WHEN @Marks >= 70 THEN 'B' WHEN @Marks >= 65 THEN 'B-'
    WHEN @Marks >= 60 THEN 'C+' WHEN @Marks >= 55 THEN 'C' WHEN @Marks >= 50 THEN 'C-' ELSE 'F' END
END
GO

CREATE FUNCTION fn_CalculateCGPA (@StudentID INT) RETURNS DECIMAL(3,2) AS BEGIN
    DECLARE @TotalPoints DECIMAL(10,2) = 0, @TotalCredits INT = 0;
    SELECT @TotalPoints = SUM(c.Credits * CASE g.LetterGrade WHEN 'A+' THEN 4.0 WHEN 'A' THEN 4.0 WHEN 'A-' THEN 3.7 WHEN 'B+' THEN 3.3 WHEN 'B' THEN 3.0 WHEN 'B-' THEN 2.7 WHEN 'C+' THEN 2.3 WHEN 'C' THEN 2.0 WHEN 'C-' THEN 1.7 ELSE 0.0 END), @TotalCredits = SUM(c.Credits)
    FROM Grades g JOIN Enrollments e ON g.EnrollmentID = e.EnrollmentID JOIN Sections s ON e.SectionID = s.SectionID JOIN Courses c ON s.CourseID = c.CourseID WHERE g.StudentID = @StudentID AND g.LetterGrade IS NOT NULL;
    IF @TotalCredits = 0 RETURN 0.0;
    RETURN @TotalPoints / @TotalCredits;
END
GO

CREATE FUNCTION fn_IsLibraryItemAvailable (@ItemID INT) RETURNS BIT AS BEGIN
    DECLARE @Available BIT = 0; SELECT @Available = CASE WHEN AvailableCopies > 0 THEN 1 ELSE 0 END FROM LibraryItems WHERE ItemID = @ItemID; RETURN @Available;
END
GO

CREATE FUNCTION fn_GetOutstandingFee (@StudentID INT) RETURNS DECIMAL(18,2) AS BEGIN
    DECLARE @Balance DECIMAL(18,2) = 0; SELECT @Balance = Balance FROM Students WHERE StudentID = @StudentID; RETURN ISNULL(@Balance, 0);
END
GO

CREATE FUNCTION fn_GetAttendancePercentage (@EnrollmentID INT) RETURNS DECIMAL(5,2) AS BEGIN
    DECLARE @TotalClasses INT = 0, @Attended INT = 0;
    SELECT @TotalClasses = COUNT(*), @Attended = SUM(CAST(IsPresent AS INT)) FROM Attendance WHERE EnrollmentID = @EnrollmentID;
    IF @TotalClasses = 0 RETURN 0.0; RETURN (@Attended * 100.0) / @TotalClasses;
END
GO

-- =========================================================================
-- TRIGGERS - 6
-- =========================================================================

CREATE TRIGGER trg_AfterEnrollment ON Enrollments AFTER INSERT AS BEGIN
    UPDATE s SET SeatCount = SeatCount + 1 FROM Sections s INNER JOIN inserted i ON s.SectionID = i.SectionID;
END
GO

CREATE TRIGGER trg_AfterGradeInsert ON Grades AFTER INSERT, UPDATE AS BEGIN
    UPDATE g SET LetterGrade = dbo.fn_GetLetterGrade(i.Marks) FROM Grades g INNER JOIN inserted i ON g.GradeID = i.GradeID WHERE i.Marks IS NOT NULL;
END
GO

CREATE TRIGGER trg_AfterFeePayment ON Payments AFTER INSERT AS BEGIN
    UPDATE s SET Balance = Balance - i.Amount FROM Students s INNER JOIN Fees f ON f.StudentID = s.StudentID INNER JOIN inserted i ON f.FeeID = i.FeeID;
    UPDATE f SET IsPaid = CASE WHEN f.Amount <= (SELECT SUM(Amount) FROM Payments WHERE FeeID = f.FeeID) THEN 1 ELSE 0 END FROM Fees f INNER JOIN inserted i ON f.FeeID = i.FeeID;
END
GO

CREATE TRIGGER trg_AuditStudentUpdate ON Students AFTER UPDATE AS BEGIN
    INSERT INTO AuditLog (TableName, RecordID, OldValue, NewValue) SELECT 'Students', i.StudentID, CONCAT('Email:', d.Email, ', Balance:', d.Balance), CONCAT('Email:', i.Email, ', Balance:', i.Balance) FROM inserted i INNER JOIN deleted d ON i.StudentID = d.StudentID;
END
GO

CREATE TRIGGER trg_PreventDuplicateEnrollment ON Enrollments INSTEAD OF INSERT AS BEGIN
    IF EXISTS (SELECT 1 FROM Enrollments e INNER JOIN inserted i ON e.StudentID = i.StudentID AND e.SectionID = i.SectionID) BEGIN RAISERROR('Student is already enrolled in this section.', 16, 1); RETURN; END
    IF EXISTS (SELECT 1 FROM Sections s INNER JOIN inserted i ON s.SectionID = i.SectionID WHERE s.SeatCount >= s.MaxSeats) BEGIN RAISERROR('Section is full.', 16, 1); RETURN; END
    INSERT INTO Enrollments (StudentID, SectionID, EnrollmentDate) SELECT StudentID, SectionID, ISNULL(EnrollmentDate, GETDATE()) FROM inserted;
END
GO

CREATE TRIGGER trg_AfterLibraryReturn ON Borrowings AFTER UPDATE AS BEGIN
    IF UPDATE(IsReturned) BEGIN UPDATE li SET AvailableCopies = AvailableCopies + 1 FROM LibraryItems li INNER JOIN inserted i ON li.ItemID = i.ItemID INNER JOIN deleted d ON i.BorrowID = d.BorrowID WHERE i.IsReturned = 1 AND d.IsReturned = 0; END
END
GO

-- =========================================================================
-- VIEWS & ADVANCED SQL - 8 Views
-- =========================================================================

CREATE VIEW vw_StudentDashboard AS SELECT s.StudentID, s.Name, s.Email, s.Balance, dbo.fn_CalculateCGPA(s.StudentID) AS CGPA FROM Students s;
GO

CREATE VIEW vw_FeeDefaulters AS SELECT s.StudentID, s.Name, s.Email, f.FeeID, f.Amount, f.DueDate FROM Students s JOIN Fees f ON s.StudentID = f.StudentID WHERE f.IsPaid = 0 AND f.DueDate < GETDATE();
GO

CREATE VIEW vw_CourseCatalog WITH SCHEMABINDING AS SELECT c.CourseID, c.Name AS CourseName, c.Credits, d.Name AS DepartmentName FROM dbo.Courses c JOIN dbo.Departments d ON c.DepartmentID = d.DepartmentID;
GO

CREATE VIEW vw_FacultyDirectory WITH SCHEMABINDING AS SELECT f.FacultyID, f.Name, f.Email, d.Name AS DepartmentName FROM dbo.Faculty f JOIN dbo.Departments d ON f.DepartmentID = d.DepartmentID;
GO

CREATE VIEW vw_ActiveSections AS SELECT s.SectionID, c.Name AS CourseName, sem.Name AS Semester, f.Name AS FacultyName, s.SeatCount, s.MaxSeats FROM Sections s JOIN Courses c ON s.CourseID = c.CourseID JOIN Semesters sem ON s.SemesterID = sem.SemesterID JOIN Faculty f ON s.FacultyID = f.FacultyID;
GO

CREATE VIEW vw_HostelOccupancy AS SELECT h.Name AS HostelName, hr.RoomNumber, hr.Capacity, hr.Occupancy FROM Hostels h JOIN HostelRooms hr ON h.HostelID = hr.HostelID;
GO

CREATE VIEW vw_LibraryInventory AS SELECT ItemID, Title, ItemType, TotalCopies, AvailableCopies, (TotalCopies - AvailableCopies) AS BorrowedCopies FROM LibraryItems;
GO

CREATE VIEW vw_PrerequisitesCTE AS WITH CoursePrereqs AS (SELECT c.CourseID, c.Name, p.PrerequisiteCourseID, 1 AS Level FROM Courses c LEFT JOIN Prerequisites p ON c.CourseID = p.CourseID UNION ALL SELECT cp.CourseID, cp.Name, p.PrerequisiteCourseID, cp.Level + 1 FROM CoursePrereqs cp JOIN Prerequisites p ON cp.PrerequisiteCourseID = p.CourseID) SELECT * FROM CoursePrereqs;
GO

-- =========================================================================
-- STORED PROCEDURES - 13
-- =========================================================================

CREATE PROCEDURE ProcessFeePayment @FeeID INT, @Amount DECIMAL(18,2) AS BEGIN
    BEGIN TRY BEGIN TRANSACTION; INSERT INTO Payments (FeeID, Amount) VALUES (@FeeID, @Amount); COMMIT TRANSACTION; END TRY
    BEGIN CATCH ROLLBACK TRANSACTION; THROW; END CATCH
END
GO

CREATE PROCEDURE GenerateTranscript @StudentID INT AS BEGIN
    SELECT sem.Name AS Semester, c.Name AS CourseName, g.Marks, g.LetterGrade, SUM(c.Credits) OVER (ORDER BY sem.StartDate) AS RunningTotalCredits FROM Grades g JOIN Enrollments e ON g.EnrollmentID = e.EnrollmentID JOIN Sections s ON e.SectionID = s.SectionID JOIN Courses c ON s.CourseID = c.CourseID JOIN Semesters sem ON s.SemesterID = sem.SemesterID WHERE g.StudentID = @StudentID;
END
GO

CREATE PROCEDURE CalculateSemesterGPA @StudentID INT, @SemesterID INT AS BEGIN
    DECLARE @GPA DECIMAL(3,2); SELECT @GPA = SUM(c.Credits * CASE g.LetterGrade WHEN 'A+' THEN 4.0 WHEN 'A' THEN 4.0 WHEN 'A-' THEN 3.7 WHEN 'B+' THEN 3.3 WHEN 'B' THEN 3.0 WHEN 'B-' THEN 2.7 WHEN 'C+' THEN 2.3 WHEN 'C' THEN 2.0 WHEN 'C-' THEN 1.7 ELSE 0.0 END) / NULLIF(SUM(c.Credits), 0) FROM Grades g JOIN Enrollments e ON g.EnrollmentID = e.EnrollmentID JOIN Sections s ON e.SectionID = s.SectionID JOIN Courses c ON s.CourseID = c.CourseID WHERE g.StudentID = @StudentID AND s.SemesterID = @SemesterID; SELECT ISNULL(@GPA, 0) AS SemesterGPA;
END
GO

CREATE PROCEDURE MarkAttendance @EnrollmentID INT, @ClassDate DATE, @IsPresent BIT AS BEGIN
    BEGIN TRY BEGIN TRANSACTION; INSERT INTO Attendance (EnrollmentID, ClassDate, IsPresent) VALUES (@EnrollmentID, @ClassDate, @IsPresent); COMMIT TRANSACTION; END TRY
    BEGIN CATCH ROLLBACK TRANSACTION; THROW; END CATCH
END
GO

CREATE PROCEDURE AllocateHostelRoom @StudentID INT, @RoomID INT AS BEGIN
    BEGIN TRY BEGIN TRANSACTION; IF (SELECT Occupancy FROM HostelRooms WHERE RoomID = @RoomID) >= (SELECT Capacity FROM HostelRooms WHERE RoomID = @RoomID) BEGIN RAISERROR('Room is at full capacity', 16, 1); END INSERT INTO RoomAllocations (StudentID, RoomID) VALUES (@StudentID, @RoomID); UPDATE HostelRooms SET Occupancy = Occupancy + 1 WHERE RoomID = @RoomID; COMMIT TRANSACTION; END TRY
    BEGIN CATCH ROLLBACK TRANSACTION; THROW; END CATCH
END
GO

CREATE PROCEDURE IssueLibraryBook @StudentID INT, @ItemID INT, @DueDate DATE AS BEGIN
    BEGIN TRY BEGIN TRANSACTION; IF dbo.fn_IsLibraryItemAvailable(@ItemID) = 0 BEGIN RAISERROR('Item not available', 16, 1); END INSERT INTO Borrowings (StudentID, ItemID, DueDate) VALUES (@StudentID, @ItemID, @DueDate); UPDATE LibraryItems SET AvailableCopies = AvailableCopies - 1 WHERE ItemID = @ItemID; COMMIT TRANSACTION; END TRY
    BEGIN CATCH ROLLBACK TRANSACTION; THROW; END CATCH
END
GO

CREATE PROCEDURE ReturnLibraryBook @BorrowID INT AS BEGIN
    BEGIN TRY BEGIN TRANSACTION; UPDATE Borrowings SET ReturnDate = GETDATE(), IsReturned = 1 WHERE BorrowID = @BorrowID; COMMIT TRANSACTION; END TRY
    BEGIN CATCH ROLLBACK TRANSACTION; THROW; END CATCH
END
GO

CREATE PROCEDURE AddExamResult @EnrollmentID INT, @StudentID INT, @Marks DECIMAL(5,2) AS BEGIN
    BEGIN TRY BEGIN TRANSACTION; IF EXISTS (SELECT 1 FROM Grades WHERE EnrollmentID = @EnrollmentID) BEGIN UPDATE Grades SET Marks = @Marks WHERE EnrollmentID = @EnrollmentID; END ELSE BEGIN INSERT INTO Grades (EnrollmentID, StudentID, Marks) VALUES (@EnrollmentID, @StudentID, @Marks); END COMMIT TRANSACTION; END TRY
    BEGIN CATCH ROLLBACK TRANSACTION; THROW; END CATCH
END
GO

CREATE PROCEDURE GetStudentReport AS BEGIN
    SELECT StudentID, Name, dbo.fn_CalculateCGPA(StudentID) AS CGPA, RANK() OVER (ORDER BY dbo.fn_CalculateCGPA(StudentID) DESC) AS StudentRank FROM Students;
END
GO

CREATE PROCEDURE GetFacultyWorkload @SemesterID INT AS BEGIN
    SELECT f.Name, COUNT(s.SectionID) AS TotalSections, SUM(c.Credits) AS TotalCreditsTaught FROM Faculty f JOIN Sections s ON f.FacultyID = s.FacultyID JOIN Courses c ON s.CourseID = c.CourseID WHERE s.SemesterID = @SemesterID GROUP BY f.Name;
END
GO

CREATE PROCEDURE GetDepartmentEnrollment AS BEGIN
    SELECT d.Name AS Department, COUNT(e.EnrollmentID) AS TotalEnrollments, DENSE_RANK() OVER (ORDER BY COUNT(e.EnrollmentID) DESC) AS DeptRank FROM Departments d JOIN Courses c ON d.DepartmentID = c.DepartmentID JOIN Sections s ON c.CourseID = s.CourseID JOIN Enrollments e ON s.SectionID = e.SectionID GROUP BY d.Name;
END
GO

CREATE PROCEDURE GenerateFeeSlip @StudentID INT, @SemesterID INT AS BEGIN
    SELECT s.Name AS StudentName, sem.Name AS Semester, f.Amount AS TotalFee, ISNULL((SELECT SUM(Amount) FROM Payments WHERE FeeID = f.FeeID), 0) AS AmountPaid, f.Amount - ISNULL((SELECT SUM(Amount) FROM Payments WHERE FeeID = f.FeeID), 0) AS BalanceDue, f.DueDate FROM Fees f JOIN Students s ON f.StudentID = s.StudentID JOIN Semesters sem ON f.SemesterID = sem.SemesterID WHERE f.StudentID = @StudentID AND f.SemesterID = @SemesterID;
END
GO

CREATE PROCEDURE SearchCourses @CourseName NVARCHAR(100) = NULL, @DepartmentID INT = NULL, @MinCredits INT = NULL AS BEGIN
    DECLARE @SQL NVARCHAR(MAX) = 'SELECT * FROM vw_CourseCatalog WHERE 1=1'; IF @CourseName IS NOT NULL SET @SQL = @SQL + ' AND CourseName LIKE ''%'' + @pCourseName + ''%'''; IF @DepartmentID IS NOT NULL SET @SQL = @SQL + ' AND DepartmentName = (SELECT Name FROM Departments WHERE DepartmentID = @pDepartmentID)'; IF @MinCredits IS NOT NULL SET @SQL = @SQL + ' AND Credits >= @pMinCredits';
    EXEC sp_executesql @SQL, N'@pCourseName NVARCHAR(100), @pDepartmentID INT, @pMinCredits INT', @pCourseName = @CourseName, @pDepartmentID = @DepartmentID, @pMinCredits = @MinCredits;
END
GO

CREATE PROCEDURE GetSemesterAttendancePivot @SectionID INT AS BEGIN
    DECLARE @cols AS NVARCHAR(MAX), @query AS NVARCHAR(MAX);
    SELECT @cols = STUFF((SELECT DISTINCT ',' + QUOTENAME(CAST(ClassDate AS VARCHAR)) FROM Attendance a JOIN Enrollments e ON a.EnrollmentID = e.EnrollmentID WHERE e.SectionID = @SectionID FOR XML PATH(''), TYPE).value('.', 'NVARCHAR(MAX)'), 1, 1, '');
    IF @cols IS NOT NULL BEGIN SET @query = 'SELECT StudentName, ' + @cols + ' FROM (SELECT s.Name AS StudentName, a.ClassDate, a.IsPresent FROM Attendance a JOIN Enrollments e ON a.EnrollmentID = e.EnrollmentID JOIN Students s ON e.StudentID = s.StudentID WHERE e.SectionID = ' + CAST(@SectionID AS VARCHAR) + ') x PIVOT (MAX(IsPresent) FOR ClassDate IN (' + @cols + ')) p'; EXEC sp_executesql @query; END
END
GO

CREATE TYPE dbo.GradesTableType AS TABLE (EnrollmentID INT, StudentID INT, Marks DECIMAL(5,2));
GO
CREATE PROCEDURE ImportBulkGrades @GradesTable dbo.GradesTableType READONLY AS BEGIN
    MERGE Grades AS target USING @GradesTable AS source ON (target.EnrollmentID = source.EnrollmentID AND target.StudentID = source.StudentID) WHEN MATCHED THEN UPDATE SET target.Marks = source.Marks WHEN NOT MATCHED BY TARGET THEN INSERT (EnrollmentID, StudentID, Marks) VALUES (source.EnrollmentID, source.StudentID, source.Marks);
END
GO

-- =========================================================================
-- SECURITY & ROW-LEVEL SECURITY
-- =========================================================================

CREATE ROLE db_student;
CREATE ROLE db_faculty;
CREATE ROLE db_admin;
CREATE ROLE db_finance;
GO

GRANT SELECT ON vw_StudentDashboard TO db_student;
GRANT EXECUTE ON ProcessFeePayment TO db_finance;
GRANT SELECT ON vw_FeeDefaulters TO db_finance;
GRANT EXECUTE ON SearchCourses TO db_student, db_faculty, db_admin;
GO

CREATE SCHEMA Security;
GO

CREATE FUNCTION Security.fn_rls_StudentPredicate(@StudentID INT) RETURNS TABLE WITH SCHEMABINDING AS RETURN SELECT 1 AS fn_securitypredicate_result WHERE @StudentID = CAST(SESSION_CONTEXT(N'StudentID') AS INT) OR IS_MEMBER('db_admin') = 1;
GO

CREATE SECURITY POLICY Security.StudentDataPolicy ADD FILTER PREDICATE Security.fn_rls_StudentPredicate(StudentID) ON dbo.Enrollments, ADD BLOCK PREDICATE Security.fn_rls_StudentPredicate(StudentID) ON dbo.Enrollments, ADD FILTER PREDICATE Security.fn_rls_StudentPredicate(StudentID) ON dbo.Grades, ADD BLOCK PREDICATE Security.fn_rls_StudentPredicate(StudentID) ON dbo.Grades WITH (STATE = ON);
GO
