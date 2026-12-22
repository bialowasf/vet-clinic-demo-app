CREATE TABLE Vets (Code TEXT PRIMARY KEY, Name TEXT NOT NULL);
CREATE TABLE Appointments (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    VetCode TEXT NOT NULL REFERENCES Vets(Code),
    PetName TEXT NOT NULL,
    OwnerName TEXT NOT NULL,
    Start TEXT NOT NULL,
    DurationMinutes INTEGER NOT NULL,
    Status TEXT NOT NULL DEFAULT 'Scheduled');

INSERT INTO Vets VALUES ('V01', 'Anna Kot'), ('V02', 'Marek Lis');
INSERT INTO Appointments (VetCode, PetName, OwnerName, Start, DurationMinutes) VALUES
    ('V01', 'Burek', 'Ewa Nowak', '2027-03-12T09:00:00', 30),
    ('V01', 'Mruczek', 'Jan Wiśniewski', '2027-03-12T10:00:00', 45),
    ('V01', 'Reks', 'Olga Maj', '2027-03-12T11:00:00', 30),
    ('V02', 'Azor', 'Piotr Lewandowski', '2027-03-12T10:00:00', 30);
