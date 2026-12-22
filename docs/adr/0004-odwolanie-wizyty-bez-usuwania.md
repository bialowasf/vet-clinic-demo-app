# 0004. Odwołanie wizyty bez usuwania wiersza

## Status

Zaakceptowana

## Kontekst

Recepcja odwołuje wizyty na prośbę opiekunów. Przychodnia chce wiedzieć, ile wizyt odwołano i kiedy, a termin odwołanej wizyty ma być wolny dla kolejnych rezerwacji.

## Decyzja

Tabela `Appointments` ma kolumnę `Status` z wartościami `Scheduled` i `Cancelled`. Odwołanie zmienia status i nie usuwa wiersza. Reguła kolizji pomija wizyty odwołane. Lista v1 nie pokazuje wizyt odwołanych, a lista v2 pokazuje wszystkie ze statusem. Odwołanie jest możliwe najpóźniej 2 godziny przed początkiem wizyty.

Odrzuciliśmy fizyczne usuwanie wiersza, bo traci historię wizyt. Odrzuciliśmy osobną tabelę wizyt odwołanych, bo każde zapytanie o dzień musiałoby łączyć dwie tabele.

## Konsekwencje

- Historia wizyt zostaje w bazie i można ją raportować.
- Termin odwołanej wizyty można zarezerwować ponownie.
- Minus: każde zapytanie o wizyty musi świadomie filtrować status. Zapomniany warunek pokaże wizytę odwołaną jako zaplanowaną.
- Minus: tabela rośnie o wizyty odwołane. Przy bazie w pamięci (ADR 0001) nie ma to znaczenia, ale ma przy zmianie tej decyzji.
