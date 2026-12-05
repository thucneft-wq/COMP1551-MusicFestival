/*
COMP1551 Music Festival Management - physical schema
Target: Oracle MySQL 8.0.16+ / MySQL 8.4; InnoDB; UTF-8.
Not a MariaDB/XAMPP script: the MySQL 0900 collations are intentional.

RUN FIRST, in a fresh connection with no pending transaction.
Use MySQL Workbench or the mysql client with stop-on-error enabled.
Do NOT use --force or continue after an error.
This creates a NEW database named comp1551_festival. It does not drop data.
If that database already exists, STOP and inspect it. For a fresh rebuild,
choose an unused database name in BOTH files; do not delete existing work.
DDL commits implicitly: a failed schema build is not rolled back as a unit.

Physical choices (not extra requirements from the brief):
Name 150, Telephone 30, Email 254, BusinessName 200, catalogue Name 80 chars.
Money uses DECIMAL(10,2): 8 integer digits and 2 fractional digits.
Match these capacities in C# validation; reject overflow/excess precision
before saving. No currency or non-negative-money policy is inferred here.
INT IDs match C# int; normal application inserts omit generated IDs.

Application contract:
- Trim surrounding whitespace from email BEFORE saving or checking duplicates.
- Stored emails contain no whitespace; compare using the Email column's
  accent-sensitive, case-insensitive collation (not the database default).
- The SQL unique key remains the final defence against concurrent duplicates.
- Business validation requires exactly 2 DISTINCT genres / 3 DISTINCT categories.
- Service and repository must ensure one matching subtype per person,
  immutable PersonID/Role, and atomic writes. PK/FK alone do not enforce these.
- To delete: link rows, then subtype, then People, all in one transaction.
  Shared catalogue rows are retained. There are no automatic cascades.

AI attribution: "The SQL between BEGIN and END below was generated with
OpenAI ChatGPT on 18 October 2026 from the coursework, approved Task 1
baseline and ERD. It requires student review and runtime verification."
Sources: supplied Lecture9 (tables, keys, transactions), Lecture10 (SQL/JOIN).
https://dev.mysql.com/doc/refman/8.4/en/create-table-check-constraints.html
https://dev.mysql.com/doc/refman/8.4/en/charset-mysql.html
Confirm the lecturer's required quotation format for executable source code.
*/

-- BEGIN AI-GENERATED SQL QUOTATION "
SET NAMES utf8mb4;
-- Add strict mode for this connection only, preserving other enabled modes.
SET SESSION sql_mode = CONCAT_WS(',', @@SESSION.sql_mode, 'STRICT_TRANS_TABLES');

CREATE DATABASE comp1551_festival
    CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_as_cs;
USE comp1551_festival;

-- 1. Shared person details and global email uniqueness.
CREATE TABLE People (
    PersonID INT NOT NULL AUTO_INCREMENT,
    Name VARCHAR(150) NOT NULL,
    Telephone VARCHAR(30) NOT NULL,
    Email VARCHAR(254) COLLATE utf8mb4_0900_as_ci NOT NULL,
    Role VARCHAR(9) NOT NULL,
    CONSTRAINT pk_people PRIMARY KEY (PersonID),
    CONSTRAINT uq_people_email UNIQUE (Email),
    CONSTRAINT chk_people_name CHECK (REGEXP_LIKE(Name, '[^[:space:]]')),
    CONSTRAINT chk_people_telephone CHECK (REGEXP_LIKE(Telephone, '[^[:space:]]')),
    -- This is a storage-normalisation check, not a full email-format validator.
    CONSTRAINT chk_people_email CHECK (
        CHAR_LENGTH(Email) > 0 AND NOT REGEXP_LIKE(Email, '[[:space:]]')
    ),
    CONSTRAINT chk_people_role CHECK (Role IN ('Performer', 'Crew', 'Vendor'))
) ENGINE=InnoDB;

-- 2. Role-specific rows share the same identity as their People row.
CREATE TABLE Performers (
    PersonID INT NOT NULL,
    Fee DECIMAL(10,2) NOT NULL,
    CONSTRAINT pk_performers PRIMARY KEY (PersonID),
    CONSTRAINT fk_performers_people FOREIGN KEY (PersonID)
        REFERENCES People (PersonID) ON DELETE RESTRICT ON UPDATE RESTRICT
) ENGINE=InnoDB;

CREATE TABLE Crew (
    PersonID INT NOT NULL,
    HourlyRate DECIMAL(10,2) NOT NULL,
    EmploymentType VARCHAR(8) NOT NULL,
    WeeklyHours INT NOT NULL,
    CONSTRAINT pk_crew PRIMARY KEY (PersonID),
    CONSTRAINT fk_crew_people FOREIGN KEY (PersonID)
        REFERENCES People (PersonID) ON DELETE RESTRICT ON UPDATE RESTRICT,
    CONSTRAINT chk_crew_type CHECK (EmploymentType IN ('FullTime', 'PartTime')),
    CONSTRAINT chk_crew_hours CHECK (
        (EmploymentType = 'FullTime' AND WeeklyHours BETWEEN 25 AND 40)
        OR (EmploymentType = 'PartTime' AND WeeklyHours BETWEEN 1 AND 24)
    )
) ENGINE=InnoDB;

CREATE TABLE Vendors (
    PersonID INT NOT NULL,
    BusinessName VARCHAR(200) NOT NULL,
    CONSTRAINT pk_vendors PRIMARY KEY (PersonID),
    CONSTRAINT fk_vendors_people FOREIGN KEY (PersonID)
        REFERENCES People (PersonID) ON DELETE RESTRICT ON UPDATE RESTRICT,
    CONSTRAINT chk_vendors_name CHECK (REGEXP_LIKE(BusinessName, '[^[:space:]]'))
) ENGINE=InnoDB;

-- 3. Reusable reference data, shared by multiple people.
CREATE TABLE Genres (
    GenreID INT NOT NULL AUTO_INCREMENT,
    Name VARCHAR(80) NOT NULL,
    CONSTRAINT pk_genres PRIMARY KEY (GenreID),
    CONSTRAINT chk_genres_name CHECK (REGEXP_LIKE(Name, '[^[:space:]]'))
) ENGINE=InnoDB;

CREATE TABLE ProductCategories (
    CategoryID INT NOT NULL AUTO_INCREMENT,
    Name VARCHAR(80) NOT NULL,
    CONSTRAINT pk_product_categories PRIMARY KEY (CategoryID),
    CONSTRAINT chk_categories_name CHECK (REGEXP_LIKE(Name, '[^[:space:]]'))
) ENGINE=InnoDB;

-- 4. Composite keys prevent duplicate pairs, not duplicate individual IDs.
CREATE TABLE PerformerGenres (
    PersonID INT NOT NULL,
    GenreID INT NOT NULL,
    CONSTRAINT pk_performer_genres PRIMARY KEY (PersonID, GenreID),
    CONSTRAINT fk_pg_performers FOREIGN KEY (PersonID)
        REFERENCES Performers (PersonID) ON DELETE RESTRICT ON UPDATE RESTRICT,
    CONSTRAINT fk_pg_genres FOREIGN KEY (GenreID)
        REFERENCES Genres (GenreID) ON DELETE RESTRICT ON UPDATE RESTRICT
) ENGINE=InnoDB;

CREATE TABLE VendorCategories (
    PersonID INT NOT NULL,
    CategoryID INT NOT NULL,
    CONSTRAINT pk_vendor_categories PRIMARY KEY (PersonID, CategoryID),
    CONSTRAINT fk_vc_vendors FOREIGN KEY (PersonID)
        REFERENCES Vendors (PersonID) ON DELETE RESTRICT ON UPDATE RESTRICT,
    CONSTRAINT fk_vc_categories FOREIGN KEY (CategoryID)
        REFERENCES ProductCategories (CategoryID) ON DELETE RESTRICT ON UPDATE RESTRICT
) ENGINE=InnoDB;

-- Read-only inspection: expect exactly the eight ERD tables.
SHOW TABLES;
-- END AI-GENERATED SQL QUOTATION "
