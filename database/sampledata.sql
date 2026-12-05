/*
COMP1551 Music Festival Management - fictional learning fixtures
RUN SECOND, after databasescheme.sql succeeds on Oracle MySQL 8.0.16+.
Use a fresh connection, no pending transaction, and no concurrent writers.
Run the WHOLE file in MySQL Workbench / mysql (not statement-by-statement).
Stop on errors; never use --force. All eight tables must initially be empty.
Required privileges on this coursework schema: SELECT, INSERT, CREATE ROUTINE,
EXECUTE and ALTER ROUTINE (to remove the helper created by this file).

The procedure is only a seed-file safety wrapper, not application architecture.
An error or SQL warning rolls back its inserts and is reported to the caller.
On success the helper is removed; application CRUD belongs in C# Repository.
If a failed run leaves SeedCourseworkSample behind, inspect the failure and
the table contents, then fix the cause and CALL that helper again. Do not
delete data to make a failed seed appear successful. A non-empty database
is intentionally rejected; this is NOT an upsert or reset script.

Fixed IDs make the teaching example reproducible. Normal application INSERTs
omit PersonID and read the generated ID. Explicit seed IDs also advance the
AUTO_INCREMENT counter. All names/contacts below are fictitious; emails use
the example.com domain. Monetary values illustrate storage, not currency.
Expected counts: 6 People, 2 Performers, 2 Crew, 2 Vendors, 3 Genres,
4 ProductCategories, 4 PerformerGenres and 6 VendorCategories.

AI attribution: "The SQL between BEGIN and END below was generated with
OpenAI ChatGPT on 18 October 2026 from the coursework and ERD."
https://dev.mysql.com/doc/refman/8.4/en/declare-handler.html
Confirm the lecturer's required quotation format for executable source code.
*/

-- BEGIN AI-GENERATED SQL QUOTATION "
SET NAMES utf8mb4;
SET SESSION sql_mode = CONCAT_WS(',', @@SESSION.sql_mode, 'STRICT_TRANS_TABLES');
USE comp1551_festival;

-- DELIMITER is a client instruction: allow semicolons inside the procedure.
DELIMITER $$
CREATE PROCEDURE SeedCourseworkSample()
SQL SECURITY INVOKER
BEGIN
    DECLARE EXIT HANDLER FOR SQLEXCEPTION, SQLWARNING
    BEGIN
        ROLLBACK;
        RESIGNAL;
    END;

    START TRANSACTION;
    IF EXISTS (SELECT 1 FROM People)
       OR EXISTS (SELECT 1 FROM Performers)
       OR EXISTS (SELECT 1 FROM Crew)
       OR EXISTS (SELECT 1 FROM Vendors)
       OR EXISTS (SELECT 1 FROM Genres)
       OR EXISTS (SELECT 1 FROM ProductCategories)
       OR EXISTS (SELECT 1 FROM PerformerGenres)
       OR EXISTS (SELECT 1 FROM VendorCategories) THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'Seed refused: coursework tables must be empty.';
    END IF;

    -- Insert parent/reference rows before rows that refer to them.
    INSERT INTO Genres (GenreID, Name) VALUES
        (1, 'Rock'), (2, 'Pop'), (3, 'Electronic');

    INSERT INTO ProductCategories (CategoryID, Name) VALUES
        (1, 'Food'), (2, 'Drinks'), (3, 'Merchandise'), (4, 'Accessories');

    INSERT INTO People (PersonID, Name, Telephone, Email, Role) VALUES
        (101, 'Alex Morgan', '0000000101', 'alex.performer@example.com', 'Performer'),
        (102, 'Jamie Lee', '0000000102', 'jamie.performer@example.com', 'Performer'),
        (201, 'Taylor Green', '0000000201', 'taylor.crew@example.com', 'Crew'),
        (202, 'Casey Brown', '0000000202', 'casey.crew@example.com', 'Crew'),
        (301, 'Jordan White', '0000000301', 'jordan.vendor@example.com', 'Vendor'),
        (302, 'Riley Jones', '0000000302', 'riley.vendor@example.com', 'Vendor');

    INSERT INTO Performers (PersonID, Fee) VALUES
        (101, 1500.00), (102, 2200.00);

    -- Cover both employment types, including valid boundary values.
    INSERT INTO Crew (PersonID, HourlyRate, EmploymentType, WeeklyHours) VALUES
        (201, 20.00, 'FullTime', 25),
        (202, 15.50, 'PartTime', 24);

    INSERT INTO Vendors (PersonID, BusinessName) VALUES
        (301, 'Festival Kitchen'), (302, 'Festival Goods');

    -- Two different genres per performer; Pop is shared to demonstrate M:N.
    INSERT INTO PerformerGenres (PersonID, GenreID) VALUES
        (101, 1), (101, 2), (102, 2), (102, 3);

    -- Three different categories per vendor; shared categories are intentional.
    INSERT INTO VendorCategories (PersonID, CategoryID) VALUES
        (301, 1), (301, 2), (301, 3),
        (302, 2), (302, 3), (302, 4);

    -- Seed-only assertions do NOT enforce these rules on later application writes.
    IF EXISTS (
        SELECT p.PersonID FROM Performers p
        LEFT JOIN PerformerGenres pg ON pg.PersonID = p.PersonID
        GROUP BY p.PersonID HAVING COUNT(pg.GenreID) <> 2
    ) OR EXISTS (
        SELECT v.PersonID FROM Vendors v
        LEFT JOIN VendorCategories vc ON vc.PersonID = v.PersonID
        GROUP BY v.PersonID HAVING COUNT(vc.CategoryID) <> 3
    ) THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'Invalid seed: genre or category counts do not match.';
    END IF;

    -- Check exactly one subtype, and that it agrees with People.Role.
    IF EXISTS (
        SELECT p.PersonID FROM People p
        LEFT JOIN Performers pf ON pf.PersonID = p.PersonID
        LEFT JOIN Crew c ON c.PersonID = p.PersonID
        LEFT JOIN Vendors v ON v.PersonID = p.PersonID
        WHERE ((pf.PersonID IS NOT NULL) + (c.PersonID IS NOT NULL)
               + (v.PersonID IS NOT NULL)) <> 1
           OR (p.Role = 'Performer' AND pf.PersonID IS NULL)
           OR (p.Role = 'Crew' AND c.PersonID IS NULL)
           OR (p.Role = 'Vendor' AND v.PersonID IS NULL)
    ) THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'Invalid seed: person role and subtype do not match.';
    END IF;

    COMMIT;
END$$
DELIMITER ;

CALL SeedCourseworkSample();
DROP PROCEDURE SeedCourseworkSample;

-- Read-only evidence queries. These are expected results, not a prefilled PASS.
SELECT 'People' AS TableName, COUNT(*) AS ActualCount, 6 AS ExpectedCount FROM People
UNION ALL SELECT 'Performers', COUNT(*), 2 FROM Performers
UNION ALL SELECT 'Crew', COUNT(*), 2 FROM Crew
UNION ALL SELECT 'Vendors', COUNT(*), 2 FROM Vendors
UNION ALL SELECT 'Genres', COUNT(*), 3 FROM Genres
UNION ALL SELECT 'ProductCategories', COUNT(*), 4 FROM ProductCategories
UNION ALL SELECT 'PerformerGenres', COUNT(*), 4 FROM PerformerGenres
UNION ALL SELECT 'VendorCategories', COUNT(*), 6 FROM VendorCategories;

-- One output row per performer, with two genres listed together.
SELECT p.PersonID, p.Name, pf.Fee,
       GROUP_CONCAT(g.Name ORDER BY g.GenreID SEPARATOR ', ') AS Genres
FROM People p
JOIN Performers pf ON pf.PersonID = p.PersonID
JOIN PerformerGenres pg ON pg.PersonID = pf.PersonID
JOIN Genres g ON g.GenreID = pg.GenreID
GROUP BY p.PersonID, p.Name, pf.Fee
ORDER BY p.PersonID;

SELECT p.PersonID, p.Name, c.HourlyRate, c.EmploymentType, c.WeeklyHours
FROM People p JOIN Crew c ON c.PersonID = p.PersonID
ORDER BY p.PersonID;

SELECT p.PersonID, p.Name AS ContactName, v.BusinessName,
       GROUP_CONCAT(pc.Name ORDER BY pc.CategoryID SEPARATOR ', ') AS Categories
FROM People p
JOIN Vendors v ON v.PersonID = p.PersonID
JOIN VendorCategories vc ON vc.PersonID = v.PersonID
JOIN ProductCategories pc ON pc.CategoryID = vc.CategoryID
GROUP BY p.PersonID, p.Name, v.BusinessName
ORDER BY p.PersonID;
-- END AI-GENERATED SQL QUOTATION "
