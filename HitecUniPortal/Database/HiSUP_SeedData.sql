-- Azure SQL Compatible Script

-- Disable Triggers
DISABLE TRIGGER ALL ON Students;
DISABLE TRIGGER ALL ON Fees;
DISABLE TRIGGER ALL ON Payments;
DISABLE TRIGGER ALL ON Enrollments;
DISABLE TRIGGER ALL ON Attendance;

-- Disable RLS Policy
ALTER SECURITY POLICY Security.StudentDataPolicy WITH (STATE = OFF);

-- Clean existing data
DELETE FROM Borrowings;
DELETE FROM LibraryItems;
DELETE FROM Payments;
DELETE FROM Fees;
DELETE FROM Grades;
DELETE FROM Attendance;
DELETE FROM Enrollments;
DELETE FROM Sections;
DELETE FROM Semesters;
DELETE FROM Prerequisites;
DELETE FROM Courses;
DELETE FROM Students;
DELETE FROM Faculty;
DELETE FROM Departments;
DELETE FROM Users;

-- Insert Users
INSERT INTO Users (Username, PasswordHash, Role)
VALUES 
('admin@hitec.edu.pk', 'hashedpwd', 'Admin'),
('faculty@hitec.edu.pk', 'hashedpwd', 'Faculty'),
('student@hitec.edu.pk', 'hashedpwd', 'Student'),
('finance@hitec.edu.pk', 'hashedpwd', 'Finance'),
('library@hitec.edu.pk', 'hashedpwd', 'Library');

-- Departments
SET IDENTITY_INSERT Departments ON;
INSERT INTO Departments (DepartmentID, Name)
VALUES 
(1, 'Computer Science'),
(2, 'Software Engineering');
SET IDENTITY_INSERT Departments OFF;

-- Faculty
SET IDENTITY_INSERT Faculty ON;
INSERT INTO Faculty (FacultyID, Name, Email, DepartmentID)
VALUES 
(1, 'Prof. Faculty User', 'faculty@hitec.edu.pk', 1),
(2, 'Dr. Ahmed', 'ahmed@hitec.edu.pk', 1);
SET IDENTITY_INSERT Faculty OFF;

-- Students
SET IDENTITY_INSERT Students ON;
INSERT INTO Students (StudentID, Name, Email, DepartmentID, Balance)
VALUES 
(1, 'Test Student', 'student@hitec.edu.pk', 1, 5000.00),
(2, 'Ali Khan', 'ali@hitec.edu.pk', 1, 0.00),
(3, 'Ayesha', 'ayesha@hitec.edu.pk', 2, 2000.00);
SET IDENTITY_INSERT Students OFF;

-- Courses
SET IDENTITY_INSERT Courses ON;
INSERT INTO Courses (CourseID, DepartmentID, Name, Credits)
VALUES 
(1, 1, 'Introduction to Programming', 4),
(2, 1, 'Data Structures', 4),
(3, 2, 'Software Requirements', 3);
SET IDENTITY_INSERT Courses OFF;

-- Semesters
SET IDENTITY_INSERT Semesters ON;
INSERT INTO Semesters (SemesterID, Name, StartDate, EndDate)
VALUES 
(1, 'Fall 2026', '2026-09-01', '2027-01-15'),
(2, 'Spring 2026', '2026-02-01', '2026-06-15');
SET IDENTITY_INSERT Semesters OFF;

-- Sections
SET IDENTITY_INSERT Sections ON;
INSERT INTO Sections (SectionID, CourseID, SemesterID, FacultyID, MaxSeats, SeatCount)
VALUES 
(1, 1, 1, 1, 30, 2),
(2, 2, 1, 1, 30, 1),
(3, 3, 1, 2, 30, 1);
SET IDENTITY_INSERT Sections OFF;

-- Enrollments
SET IDENTITY_INSERT Enrollments ON;
INSERT INTO Enrollments (EnrollmentID, StudentID, SectionID, EnrollmentDate)
VALUES 
(1, 1, 1, GETDATE()),
(2, 1, 2, GETDATE()),
(3, 2, 1, GETDATE()),
(4, 3, 3, GETDATE());
SET IDENTITY_INSERT Enrollments OFF;

-- Attendance
INSERT INTO Attendance (EnrollmentID, ClassDate, IsPresent)
VALUES 
(1, GETDATE()-10, 1),
(1, GETDATE()-5, 1),
(1, GETDATE()-1, 0),
(2, GETDATE()-10, 1),
(2, GETDATE()-5, 1);

-- Grades
INSERT INTO Grades (EnrollmentID, StudentID, Marks, LetterGrade)
VALUES 
(1, 1, 85.5, 'A'),
(2, 1, 78.0, 'B'),
(3, 2, 90.0, 'A+');

-- Fees
SET IDENTITY_INSERT Fees ON;
INSERT INTO Fees (FeeID, StudentID, SemesterID, Amount, DueDate, IsPaid)
VALUES 
(1, 1, 1, 25000.00, GETDATE()+30, 0),
(2, 1, 2, 20000.00, GETDATE()-60, 1),
(3, 2, 1, 25000.00, GETDATE()+30, 1);
SET IDENTITY_INSERT Fees OFF;

-- Payments
SET IDENTITY_INSERT Payments ON;
INSERT INTO Payments (PaymentID, FeeID, Amount, PaymentDate)
VALUES 
(1, 2, 20000.00, GETDATE()-65),
(2, 3, 25000.00, GETDATE()-5);
SET IDENTITY_INSERT Payments OFF;

-- Library Items
SET IDENTITY_INSERT LibraryItems ON;
INSERT INTO LibraryItems (ItemID, Title, ItemType, TotalCopies, AvailableCopies)
VALUES 
(1, 'Clean Code', 'Book', 5, 5),
(2, 'Design Patterns', 'Book', 3, 2),
(3, 'Introduction to Algorithms', 'Book', 10, 10);
SET IDENTITY_INSERT LibraryItems OFF;

-- Borrowings
SET IDENTITY_INSERT Borrowings ON;
INSERT INTO Borrowings (BorrowID, StudentID, ItemID, BorrowDate, DueDate, ReturnDate, IsReturned)
VALUES 
(1, 1, 2, GETDATE()-5, GETDATE()+9, NULL, 0);
SET IDENTITY_INSERT Borrowings OFF;

-- Re-enable Triggers
ENABLE TRIGGER ALL ON Students;
ENABLE TRIGGER ALL ON Fees;
ENABLE TRIGGER ALL ON Payments;
ENABLE TRIGGER ALL ON Enrollments;
ENABLE TRIGGER ALL ON Attendance;

-- Re-enable RLS Policy
ALTER SECURITY POLICY Security.StudentDataPolicy WITH (STATE = ON);
