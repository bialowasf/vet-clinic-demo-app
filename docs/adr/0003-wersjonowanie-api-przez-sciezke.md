# 0003. Wersjonowanie API przez ścieżkę

## Status

Zaakceptowana

## Kontekst

Z `GET /api/appointments` korzysta tablica w poczekalni i aplikacja partnera, której zespół nie kontroluje. Odwołanie wizyty wymaga zwracania wizyt odwołanych i pola `status`, co zmienia znaczenie listy. Istniejący klienci nie mogą tej zmiany zobaczyć.

## Decyzja

Zmiany łamiące kontrakt trafiają do nowej wersji pod ścieżką `/api/v2/...`. Za zmianę łamiącą uznajemy usunięcie pola, zmianę typu, zmianę znaczenia i nowy rodzaj elementów w liście. Dodanie pola opcjonalnego nie łamie kontraktu. Odpowiedzi `/api/appointments` w v1 mają nagłówki `Deprecation: true` i `Sunset` z datą 2027-06-30. Testy utrwalają dokumenty `/swagger/v1/swagger.json` i `/swagger/v2/swagger.json` jako snapshoty Verify.

Odrzuciliśmy wersjonowanie przez nagłówek `Accept`, bo tablica w poczekalni nie pozwala ustawić własnych nagłówków. Odrzuciliśmy parametr `?api-version=`, bo łatwo go pominąć i wtedy klient dostaje wersję domyślną bez ostrzeżenia.

## Konsekwencje

- Wersję widać w adresie, logach i dokumentacji Swagger.
- Snapshot v1 wykrywa zmianę kontraktu, zanim trafi do review.
- Minus: do 2027-06-30 utrzymujemy dwie wersje listy wizyt i ich testy.
- Minus: format błędów zmienił się także w v1, bo kod `LAPA` jest polem dodatkowym. Klient, który porównuje całą treść błędu, zobaczy różnicę.
