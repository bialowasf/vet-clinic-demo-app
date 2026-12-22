# 0002. Feature flagi przez Microsoft.FeatureManagement z rejestrem

## Status

Zaakceptowana

## Kontekst

Niedokończone funkcje trafiały do wydań razem z poprawkami, a wydanie blokowało się, dopóki funkcja nie była gotowa. Zespół potrzebuje sposobu na wdrażanie kodu nowej funkcji przed jej włączeniem oraz na włączenie jej osobno w każdym środowisku.

## Decyzja

Każda nowa funkcjonalność wchodzi za flagą obsługiwaną przez `Microsoft.FeatureManagement.AspNetCore`. Nazwy flag są stałymi w klasie `FeatureFlags`. Flagę sprawdza wyłącznie `Clinic.Api`, a jej stan jest w sekcji `FeatureManagement` plików `appsettings.json` (wyłączona) i `appsettings.Development.json` (włączona). Każda flaga ma wpis w `docs/feature-flags.md` z właścicielem i datą usunięcia, najpóźniej 60 dni od wprowadzenia.

Odrzuciliśmy własny mechanizm oparty na `IConfiguration`, bo wymagałby utrzymania kodu, który biblioteka już zapewnia, w tym filtrów i warunków włączenia. Odrzuciliśmy też gałęzie długożyjące, bo scalanie ich po kilku tygodniach było głównym źródłem konfliktów.

## Konsekwencje

- Kod funkcji można wydać przed jej włączeniem i wyłączyć bez nowego wydania.
- Testy muszą sprawdzać oba stany flagi, więc liczba testów rośnie z każdą flagą.
- Minus: każda flaga dodaje gałąź w kodzie. Bez usuwania flag kod szybko staje się nieczytelny, dlatego flaga po dacie usunięcia blokuje wydanie. Procedurę usuwania opisuje zadanie „Usunięcie flagi” (przykład: `VisitTypes`).
- Minus: projekt zależy od zewnętrznej biblioteki i jej cyklu wydań.
