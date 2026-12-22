# 0001. Baza SQLite w pamięci procesu

## Status

Zaakceptowana

## Kontekst

System prowadzi kalendarz jednej przychodni i obsługuje kilkadziesiąt rezerwacji dziennie. Zespół nie ma administratora baz danych ani serwera, na którym mógłby utrzymywać osobną bazę. Każdy developer i każdy test potrzebuje bazy w znanym stanie początkowym.

## Decyzja

Używamy SQLite w trybie `Mode=Memory` ze współdzieloną pamięcią podręczną. Schemat i dane startowe są w `src/Clinic.Api/Seed.sql`, osadzonym w assembly. Aplikacja trzyma jedno otwarte połączenie przez cały czas działania, bo zamknięcie ostatniego połączenia usuwa bazę.

Rozważaliśmy plik SQLite na dysku. Odrzuciliśmy go, bo testy musiałyby sprzątać po sobie, a równoległe testy blokowałyby ten sam plik.

## Konsekwencje

- Każde uruchomienie aplikacji i każdy test zaczyna od identycznych danych.
- Nie trzeba instalować ani konfigurować serwera bazy.
- Minus: restart aplikacji usuwa wszystkie rezerwacje. System nie nadaje się do użycia produkcyjnego bez zmiany tej decyzji.
- Minus: SQLite przechowuje daty jako tekst, więc porównania dat zależą od stałego formatu `yyyy-MM-ddTHH:mm:ss`.
