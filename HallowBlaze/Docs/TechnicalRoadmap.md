# HallowBlaze — Technical Roadmap

> Document status: **Accepted / execution roadmap v0.12 - segment-scoped ordinary authoring and biome hierarchy accepted; earlier acceptance evidence and deferrals unchanged**
> Last verified: 2026-11-16
> Status and execution owner: **Lead (also implementation developer)**
> Kontrakt produktu: [`GameDesignContract.md`](./GameDesignContract.md)  
> Zasady pracy agentów: [`../AGENTS.md`](../AGENTS.md)

## 1. Cel dokumentu

Ten dokument zamienia kontrakt projektowy na kolejność małych, weryfikowalnych zmian technicznych. Każda karta odpowiada nie tylko na pytanie „co zrobić”, lecz także „dlaczego robimy to teraz”, czego celowo nie robić i jak udowodnić poprawność.

### Rationale — dlaczego roadmapa jest osobnym dokumentem

`GameDesignContract.md` opisuje docelowe zachowanie gry, natomiast ta roadmapa opisuje drogę od istniejącego prototypu do tego zachowania. Oddzielenie tych ról zapobiega sytuacji, w której chwilowa kolejność implementacji zaczyna po cichu zmieniać projekt gry.

## 2. Jak korzystać z roadmapy

1. The Lead selects the first unfinished card whose dependencies are satisfied.
2. Before implementation, the Lead changes `Ready` to `Active` and defines a closed write scope.
3. The Lead implements and validates that card directly under `AGENTS.md`; there is no separate Developer handoff.
4. After required checks pass, the read-only Reviewer returns `PASS`, `CHANGES_REQUIRED`, or `BLOCKED`. If independent review is unavailable, the Lead performs and discloses self-review under `AGENTS.md` without waiving tests, material findings, or human gates.
5. The Lead resolves in-scope failures and findings, reruns affected checks, and owns the `Done` or `Active` decision.
6. A `Planned` card must be rechecked and, where needed, clarified before becoming `Ready`. Configuration changes do not authorize its implementation.

Dozwolone statusy:

- `Done` — zaakceptowane i zweryfikowane;
- `Ready` — kompletne, zależności spełnione, można przydzielić;
- `Active` — ma aktualnie jednego writera;
- `Planned` — kolejność jest zaakceptowana, ale zależności nie są jeszcze spełnione;
- `Blocked` — wymaga decyzji, dostępu albo działania właściciela projektu;
- `Deferred` — świadomie poza vertical slice.

W danej chwili może istnieć najwyżej jedna karta `Active`. Równolegle można wykonywać wyłącznie niezależne audyty i review w trybie read-only.

### 2.1. Numeracja i granice kart

- Normal cards use `M<milestone>.<number>`, for example `M0.7` or `M3.2`.
- A card that is too large for one safe writer/review iteration may become a tracking umbrella with executable child cards named `M<milestone>.<card>.<child>`, for example `M3.6.1`. Every child is an independently scoped implementation and review unit and carries the complete card fields, acceptance evidence, and handoff.
- An umbrella is `Done` only after every child is accepted. A dependency on the umbrella ID means that all of its children are accepted; callers do not depend on a partially completed umbrella unless they name a specific child explicitly.
- Each card or child starts after a horizontal rule with its numbered heading. The one-writer rule still permits at most one `Active` executable card or child at a time; an umbrella tracking an active child is not a second writer lease.
- Current identifiers, including child identifiers where used, remain authoritative in dependencies, historical handoffs, execution queues, and planned validation-report names.

#### Owner-approved milestone insertion - 2026-10-28

The owner requested a dedicated repair milestone after the reported play session. New M7
contains only that repair/onboarding backlog; every previously numbered milestone from M7
onward moves forward by one, including child IDs, dependencies and gates in this roadmap:

| Previous milestone | Current milestone | Scope |
| --- | --- | --- |
| M7 | M8 | Ten-day Vertical Slice |
| M8 | M9 | Optional Post-slice Work |
| M9 | M10 | Spatial Inventory and Resource Pressure |

M0-M6 retain their identifiers and acceptance history. Existing commits, branches, stable
gameplay/content IDs and evidence filenames are not renamed. Other documents may retain
pre-insertion milestone labels; use this mapping and the task title when following those
references. Reconcile affected contract references in the owning implementation task.
This documentation-only request does not start implementation, close M4.9 or M6.6, approve
a human-playtest verdict, or activate deferred replay/inventory work.

### Rationale — dlaczego tylko jeden aktywny writer

Agenci współdzielą ten sam katalog, a Unity może automatycznie modyfikować assety, pliki `.meta`, `Library` i ustawienia. Jeden writer oraz jawny handoff redukują konflikty, przypadkową reserializację i pomieszanie zmian kilku ticketów.

## 3. Stan wyjściowy i założenia

- Repozytorium Git ma root w `E:\Repos\HallowBlaze`, a projekt Unity w `E:\Repos\HallowBlaze\HallowBlaze`.
- Projekt używa Unity `6000.3.21f1`.
- Unity Test Framework `1.6.0` jest zadeklarowany. Dwa test assemblies są zaakceptowane; końcowa bramka M0 wykonała EditMode `1/1` i PlayMode `5/5`, a Player build nie zawierał assembly testowych.
- `Visible Meta Files` jest włączone i bieżący audyt nie wykazał brakujących ani osieroconych plików `.meta`.
- Po `M0.5` aktywne są `Force Text` i `Visible Meta Files`; wszystkie 57 wspieranych scen/prefabów/animacji/kontrolerów jest w YAML, a sceny mają osobne assety `LightingSettings`. Po `M0.6` `ProjectSettings/NetworkManager.asset` nie istnieje; audyt nie wykazał binarnego pliku w objętej tymi kartami grupie.
- Rootowy `.gitignore` nadal jest źle zakotwiczony dla zagnieżdżonego projektu, ale projektowy `/.gitignore` z `M0.1` skutecznie kompensuje ten problem.
- Wyniki M0 zostały scalone do `master` przez PR #1. Preflight przed rozpoczęciem M1 wykazał czysty working tree bez zmian staged, unstaged i nieignorowanych untracked; każdą późniejszą zmianę nadal należy traktować jako własność jej autora i chronić zgodnie z `AGENTS.md`.
- Branch `M1/StateFoundation` zawiera wcześniejszą, niezaakceptowaną próbę `RunState` z commita `3d10d54`. Jej obecność nie zmienia statusu żadnej karty i nie stanowi dowodu spełnienia kryteriów `M1.2`.
- Po `M0.10` bieżący klient nie zawiera wartości Dreamlo ani transportu leaderboardu i działa wyłącznie offline. Historyczna wartość pozostaje w Git; nie wolno jej cytować, kopiować, ponownie używać ani testować przez sieć.

### 3.1. Operacyjny pre-flight Git

Git jest dostępny bez zmiany globalnego `safe.directory`, a rzeczywisty root to `E:/Repos/HallowBlaze`. Dnia 2026-08-29 wykonano `fetch --prune`: `origin/master` wskazuje `68080fa`, czyli merge PR #1 zawierający zaakceptowany tip M0 `4813b5a`. Lokalny `master` został zaktualizowany wyłącznie przez fast-forward, następnie scalony do `M1/StateFoundation` jako `b36c689`; merge zachowuje także wcześniejszy `3d10d54`. Jedyny konflikt tekstowy w `PlayerScript.cs` połączył zaakceptowane pojedyncze rozstrzygnięcie ruchu z zastaną delegacją kosztu do `RunState`; po merge nie pozostały wpisy unmerged ani zmiany w working tree.

Jeżeli błąd `unsafe repository` powróci, agent zatrzymuje zapis, zgłasza dokładny katalog i nie ustawia samodzielnie globalnego zaufania. Właściciel może jawnie zaufać wyłącznie dokładnej ścieżce repo, nigdy wildcardowi `*`.

### 3.2. Audyt zmian po baseline — 2026-08-25

Audyt objął status i diff Git, karty M0, powiązane sekcje kontraktu, statyczną walidację YAML/GUID oraz niezależną próbę EditMode w Unity `6000.3.21f1`. Nie wykonano stagingu, commita, operacji sieciowej ani rewrite'u historii.

- Repo-wide working tree ma `78` zmodyfikowanych plików, `1` usunięty i `17` untracked; brak zmian staged i konfliktów. Całość od `M0.4` wzwyż nadal nie ma osobnego checkpointu Git.
- Potwierdzono statycznie `57/57` docelowych assetów w YAML, `163/163` unikalnych GUID-ów, po jednej poprawnej referencji do każdego nowego `LightingSettings`, brak tekstowych wpisów `Missing Script` oraz usunięcie `NetworkManager.asset`.
- Niezależny EditMode batch zakończył się kodem `1` przed uruchomieniem testów. `ManageRecords.cs` zgłosił wiele `CS0106` i końcowe `CS1513` z powodu niezbilansowanych klamer; nie powstał wynik XML. PlayMode i smoke nie zostały uruchomione, ponieważ projekt nie kompiluje się.
- Próba testowa nie zmieniła hasha żadnego śledzonego ani nieignorowanego pliku. Utworzyła wyłącznie ignorowany log pod `Temp/TestResults/`.
- `M0.10` usunęło transport i wartość Dreamlo z bieżącego klienta, przywróciło kompilację oraz potwierdziło offline smoke. Właściciel 2026-08-27 odłożył leaderboard online i rotację historycznej wartości poza bieżący projekt, jawnie akceptując pozostające ryzyko historii bez deklarowania technicznego unieważnienia klucza.
- `PlayerScript.cs` usuwa drugie wywołanie `Move`, ale wraz z nim znika jedyne odtworzenie dźwięku poprawnego ruchu. Obecny test sprawdza tylko końcową pozycję po stałym czasie; nie odróżnia jednej próby od dwóch, nie sprawdza kosztu, blokady ani wyjścia.
- `com.unity.ai.assistant` został poza zakresem kart podniesiony z `2.17.0-pre.1` do `2.18.0-pre.2`. Rejestr Unity sprawdzony 2026-08-27 wskazuje `2.18.0-pre.2` jako `latest`, zgodne od Unity `6000.0`; manifest, lock i HEAD są ze sobą spójne. `M0.11` waliduje i formalnie przyjmuje ten stan bez sztucznej zmiany wersji.
- W root repo znajduje się nieśledzony `bfg-1.15.0.jar`. Brak `refs/original` i wpisów refloga wskazujących rewrite; pliku nie uruchomiono ani nie usunięto. Każda zmiana historii wymaga osobnej, jawnej autoryzacji i planu rotacji credentialu.
- `GameDesignContract.md` Appendix A nadal zawiera historyczne opisy podwójnego `Move` i pozostającego `NetworkManager.asset`; wymaga osobnej korekty po przyjęciu odpowiednich wyników, a nie może służyć jako dowód bieżącej kompilacji.

**Wniosek Coordinatora 2026-08-28:** blokady audytu zostały zamknięte: `M0.7`, `M0.8` i `M0.11` przeszły niezależne review, a pełna bramka M0 jest zielona. `M0.9` pozostaje świadomie odłożone po ukończeniu lokalnej kwarantanny `M0.10`; nie blokuje development milestone, ale zachowuje jawne ryzyko historii Git.

### Rationale — dlaczego higiena poprzedza gameplay

Nowy atlas, resolver tur i save system dotkną wielu plików. Bez poprawnego ignorowania katalogów generowanych, tekstowej serializacji i testów każda kolejna zmiana będzie trudniejsza do review, a konflikty mogą uszkodzić referencje Unity. Te zadania nie są kosmetyką — tworzą warunki do bezpiecznej rozbudowy gry i pracy agentowej.

## 4. Mapa etapów

| Etap | Rezultat | Bramka przejścia |
| --- | --- | --- |
| M0 — Safe Repository | repo jest czytelne dla Git, Unity i agentów; istnieje baseline oraz test runner | brak katalogów generowanych w statusie, tekstowe assety, zielony smoke test |
| M1 — State Foundation | pauza nie mutuje planszy, a `RunState` i `ProfileState` mają jednego właściciela i bezpieczny zapis | pause/exit są bezpieczne; restart sceny i aplikacji nie miesza profilu z runem |
| M2 — Persistent Atlas Prototype | stały graf około pięciu dni zachowuje odkrycia pomiędzy runami | tester używa wiedzy z pierwszej próby w drugiej |
| M3 — Deterministic Tactical Core | a command has one result/turn, intents are explicit, and multi-board travel has stable segment identity | explicit turn scenarios pass and route legs advance only at valid boundaries |
| M4 — Generation, Noise and Enemies | model-first generator jest walidowany, a hałas tworzy decyzje | 10 000 seedów bez softlocka; Listener jest przewidywalny |
| M5 — Tools | dwa narzędzia tworzą odmienne decyzje i alternatywne trasy | brak losowego softlocka; koszty narzędzi są czytelne |
| M6 — Landmark | systemowa zagadka łączy pchanie, płyty i bramy | każdy wariant jest rozwiązywalny; co najmniej dwa sensowne rezultaty |
| M7 - Playtest Repairs and Opening Warm-up | 3-5 opening boards precede route choice; keyboard-only play, geographical choices, attack feedback and familiar resources are supported | Closed by owner direction on 2026-11-12 with M7.21/M7.26 Deferred and unperformed manual checks retained as accepted limitations; see the M7 gate |
| M8 — Ten-day Vertical Slice | the two-biome journey has a finale, historical route-supply memory, fixed tool-source knowledge, and a summary | the player understands atlas evidence/intents/tools and wants another run |
| M9 — Optional Post-slice Work | explicitly deferred capabilities remain isolated from the validated core | each item requires its own product decision and evidence |
| M10 — Spatial Inventory and Resource Pressure | a 3×3 bag, two quick pockets, and satiety turn route knowledge into resource decisions | no duplication/loss; players choose routes from current need and learned supply |

Etapy są sekwencyjne jako bramki jakości, ale nie oznaczają masowego refaktoru. Każda karta ma pozostawić projekt w uruchamialnym stanie.

## 5. Reguły wspólne dla wszystkich kart

### 5.1. Domyślny obszar zmian

Dozwolony obszar plików w karcie jest zamkniętą listą. Pliki `.meta` odpowiadające nowym, przeniesionym lub usuniętym assetom są domyślnie częścią tego samego obszaru. `ProjectSettings`, `Packages`, sceny i prefaby są zabronione, jeśli karta nie wymienia ich jawnie.

### 5.2. Save compatibility

Do czasu powstania `M1.5` nie ma gwarancji kompatybilności prototypowych `PlayerPrefs`. Od `M1.5` każda zmiana DTO musi:

- zwiększyć `schemaVersion`, jeśli zmienia format;
- dostarczyć migrację albo jawnie odrzucić starszy zapis z bezpiecznym komunikatem;
- nigdy nie kasować pliku profilu przed utworzeniem poprawnego backupu.

### 5.3. Testy

- Czyste reguły: EditMode.
- Cykl Unity, sceny, input i prezentacja: PlayMode oraz ręczny smoke test.
- Generator: deterministyczność, osiągalność i testy wielu seedów.
- Regresja: test odtwarzający błąd, gdy jest technicznie rozsądny.

„Projekt się kompiluje” nie oznacza „testy przeszły”. Każdy handoff podaje dokładne wyniki oraz luki w weryfikacji.

### 5.4. Domyślny handoff

The Lead keeps the task, diff, scope, acceptance criteria, and actual validation evidence sufficient for review or disclosed self-review under `AGENTS.md`. Card-specific handoff fields below describe required evidence, not a separate Developer packet. Successful closeout is a brief dated status and summary; separate reports are required only for failures/blockers or an explicit request. Required manual checks and human verdicts remain explicit and cannot be replaced by agent self-review.

### Rationale — dlaczego wspólne reguły nie są kopiowane do każdej karty

Powtarzanie tych samych zasad w kilkudziesięciu miejscach tworzyłoby sprzeczne wersje. Każda karta nadal jawnie podaje własny wpływ na save, testy, obszar plików i dodatkowy handoff; ten rozdział definiuje wyłącznie niezmienny baseline.

### 5.5. Accepted future-feature readiness audit — 2026-09-27

This audit reviewed every existing milestone against the accepted multi-board route, atlas-observation, and deferred inventory contract in `GameDesignContract.md` section 27. Completed cards remain historical evidence; follow-up cards supersede their intentionally narrower assumptions.

| Existing scope | Required preparation or conclusion | Owning follow-up |
| --- | --- | --- |
| M0 | No gameplay structure is affected. Repository and Unity safety rules remain unchanged. | none |
| M1.1–M1.11 (`Done`) | Do not rewrite history. Current run schema, `Food`, node-ID route, node/day seed, and profile discovery lists are migrated explicitly rather than extended opportunistically. Pause/menu behavior remains compatible; new route/inventory state is migrated explicitly rather than added opportunistically. | M3.11, M8.4, M8.5, M10.2–M10.3 |
| M2.1–M2.8 (`Done`) | Preserve the accepted atlas prototype. Edge selection must later begin travel instead of immediately reaching its destination; node-based `BoardRequest` is replaced by a stable segment address. | M3.11–M3.12 |
| M3.1–M3.4 (`Done`) | Grid/item layers and the one-turn result remain valid. Automatic food and cost `1` are transitional behavior, explicitly replaced only by M10. | M10.2 and M10.5 |
| M3.5, M3.6, M3.10 | Keep orchestration command-agnostic, modal input draft-only, and explicit scenario coverage extensible. Portable replay/version/hash is deferred. M3.7–M3.9 need no inventory-specific redesign. | amendments in those cards, M9.7 |
| M4.1–M4.6 | Generate by stable board address; represent generic items/source IDs and a read-only resource manifest; measure segment and aggregate route supply. M4.7–M4.9 remain structurally unchanged. | amendments in those cards, M8.4–M8.5 |
| M5.1–M5.7 | Preserve ground instances until atomic commit; keep generic tool equipment separate from the bag; distinguish tool source, definition, and instance IDs. O-003 is resolved and transitional. | amendments in M5.1–M5.7, M10.5 |
| M6.1–M6.6 | Landmark/template addressing must not assume node equals one board; rewards use stable item IDs. Puzzle, solver, and gate semantics otherwise remain unchanged. | M6.1/M6.4 readiness notes, M3.11 |
| M8.1–M8.3 | Author variable segment sequences, route-aware biome/config data, truthful resource bands, and route length. | amended cards |
| M8 finale/summary/gate | Add resource observations and fixed tool-source knowledge before the finale; summaries use structured leg history; the final gate makes a separate M10 decision. | M8.4–M8.8 |
| M9.1 | A future snapshot includes active leg state, observation accumulator, and—if M10 has shipped—satiety, item instances, bag, and pockets. | amended card |
| M9.2 and M9.5 | Campaign budgets count boards/turns as well as days; accepted inventory is not part of the deferred crafting/combat/rarity proposal. M9.3, M9.4, and M9.6 require no inventory redesign. | amended cards |
| New inventory work | Do not pull backpack UI or economy into M5. Implement it only after a no-backpack playtest and an explicit owner checkpoint. | M10.1–M10.8 |

#### Rationale

The route-leg model changes identity and persistence before the bag changes UI. Establishing stable edge/segment addresses before generator work avoids later rewrites of seeds, future replay, tool locations, and atlas samples. Keeping M10 last still lets the owner play the complete no-backpack game before committing to its new economy.

### 5.6. Owner-approved diagnostic scope reduction - 2026-10-13

M3.10 is an explicit scenario-test gate, not a portable replay implementation. Every new mechanic owns concrete initial-state/command/expected-result tests and its normal save compatibility checks. Planned diagnostic snapshot, replay codec/version, canonical hash, and omission/first-divergence requirements are conditional on acceptance of deferred M9.7; they do not block M3.11/M3.12, generation, tools, atlas, mid-board saves, or M10. M9.7 must first inventory all mechanics already shipped; later mechanic tickets then extend its coverage together. Existing deterministic seed/equality hashes and accepted historical evidence are unaffected.

---

# M0 — Safe Repository

---

## `M0.1` — Project-local Unity `.gitignore`

**Status:** `Done`
**Ukończono:** 2026-08-20 — review `Pass`; 17/17 testów pozytywnych i 8/8 negatywnych `git check-ignore`.  
**Priorytet:** P0  
**Powiązany kontrakt:** Appendix A oraz sekcja 22.

**Rationale:** Rootowy `.gitignore` jest o jeden poziom za wysoko i używa zakotwiczonych wzorców, więc Git widzi wygenerowane katalogi zagnieżdżonego projektu Unity. Lokalny plik w katalogu projektu rozwiązuje problem bez modyfikowania plików poza zakresem aktualnego `AGENTS.md` i bez kasowania danych.

**Obecne zachowanie:** `Library`, `Temp`, `Logs`, `obj`, `Build`/`Builds` i podobne katalogi mogą pojawiać się jako untracked mimo istniejącego rootowego `.gitignore`.

**Oczekiwany rezultat:** Git ignoruje artefakty generowane przez Unity, IDE i buildy wewnątrz `HallowBlaze`, ale nadal widzi `Assets`, `Packages`, `ProjectSettings`, `Docs` i źródła.

**Zakres:** Utworzyć projektowy `/.gitignore` z zakotwiczonymi względem projektu regułami dla katalogów i plików generowanych. Zweryfikować reguły poleceniem `git check-ignore`, nie przez tworzenie albo usuwanie katalogów.

**Non-goals:** Nie usuwać istniejących katalogów; nie wykonywać `git clean`, `git rm`, stagingu ani commita; nie zmieniać `../.gitignore`; nie uruchamiać Unity; nie włączać `Force Text`.

**Zależności:** `AGENTS.md` i ten dokument. Brak zależności gameplayowych.

**Dozwolony obszar plików:** `/.gitignore`; status tej karty w `Docs/TechnicalRoadmap.md` może zmienić wyłącznie Coordinator.

**Kryteria akceptacji:**

- Z rootu Git `git check-ignore -v --no-index HallowBlaze/Library/probe.tmp` wskazuje regułę z projektowego `.gitignore`.
- Analogicznie ignorowane są `Temp`, `obj`, `Logs`, `Build`, `Builds`, `UserSettings`, wygenerowane solution/project files i typowe pliki IDE.
- `Assets/Scripts/GameManager.cs`, `Packages/manifest.json`, `ProjectSettings/ProjectVersion.txt`, `Docs/GameDesignContract.md`, `.vscode`, `.vsconfig` oraz pliki `.meta` nie są ignorowane.
- Żaden istniejący plik ani katalog nie został skasowany lub przeniesiony.
- Diff zawiera wyłącznie nowy `.gitignore` i ewentualną zmianę statusu wykonaną przez Coordinatora.

**Plan testów:** Uruchomić `git check-ignore -v --no-index` dla co najmniej sześciu ścieżek pozytywnych i pięciu negatywnych. Następnie sprawdzić `git status --short` z prawdziwego rootu Git i potwierdzić, że zniknęły wyłącznie artefakty objęte regułami.

**Wpływ na save i kompatybilność:** Brak. Lokalnych save'ów nie wolno dodawać do repo; ticket ich nie usuwa.

**Wymagany handoff:** Dołączyć listę sprawdzonych ścieżek, źródło każdej reguły z `git check-ignore` i porównanie statusu przed/po bez ujawniania zawartości generowanych katalogów.

---

## `M0.2` — Audyt baseline po migracji

**Status:** `Done`  
**Ukończono:** 2026-08-20 — review `Pass`; raport baseline zweryfikowany bez ustaleń P0–P3.  
**Priorytet:** P0  
**Powiązany kontrakt:** Appendix A i sekcja 22.

**Rationale:** Zastane ostrzeżenia, binarne assety i zmiany migracyjne muszą być opisane przed kolejnymi modyfikacjami. Inaczej agent może przypisać stary problem nowemu ticketowi albo „naprawić” zmianę użytkownika.

**Obecne zachowanie:** Istnieją cząstkowe obserwacje z audytu, lecz nie ma wersjonowanego baseline'u wskazującego co jest śledzone, binarne, wygenerowane i możliwe do uruchomienia.

**Oczekiwany rezultat:** `Docs/Validation/RepositoryBaseline.md` zawiera datę, wersję Unity, stan pakietów, kategorie binarnych assetów, wynik audytu `.meta`, śledzone katalogi generowane, stan testów i znane ostrzeżenia smoke testu.

**Zakres:** Audyt read-only projektu po `M0.1` oraz zapis zredagowanego raportu. Wartości wyglądających na sekrety raportuje się tylko nazwą pliku i kategorią.

**Non-goals:** Bez napraw kodu, konwersji assetów, zmiany pakietów, usuwania plików, publikacji, wywołań Dreamlo ani przepisywania historii.

**Zależności:** `M0.1`.

**Dozwolony obszar plików:** `/Docs/Validation/RepositoryBaseline.md` i jego `.meta`, jeśli Unity je utworzy później. Cała reszta tylko do odczytu.

**Kryteria akceptacji:** Raport odróżnia fakty od przypuszczeń, podaje polecenia audytowe, nie zawiera wartości Dreamlo, identyfikuje wszystkie śledzone artefakty generowane i kończy się listą znanych ograniczeń baseline'u.

**Plan testów:** `git status --short`, `git ls-files`, kontrola rozszerzeń/formatów bez otwierania sekretów, audyt par asset–`.meta`, odczyt `ProjectVersion.txt` i `Packages/manifest.json`; opcjonalny ręczny smoke w Unity tylko po potwierdzeniu, że Editor użytkownika jest zamknięty.

**Wpływ na save i kompatybilność:** Brak; raport nie może zawierać lokalnych save'ów ani danych gracza.

**Wymagany handoff:** Podać, które wyniki były możliwe do potwierdzenia, a które blokował stan Git/Unity. Każdy nowy problem otrzymuje proponowane ID follow-upu, ale nie jest naprawiany w tym tickecie.

---

## `M0.3` — Usunięcie artefaktów generowanych wyłącznie z indeksu

**Status:** `Done`  
**Ukończono:** 2026-08-20 — review `Pass`; 173 artefakty usunięte tylko z indeksu, lokalny manifest zachowany.  
**Decyzja właściciela:** 2026-08-20 — nie tworzyć osobnego archiwum; priorytetem jest minimalny bieżący indeks Git. Build może pozostać lokalnie i w istniejącej historii.  
**Priorytet:** P0  
**Powiązany kontrakt:** Appendix A i sekcja 22.

**Rationale:** `.gitignore` nie działa na pliki już śledzone. Audyt indeksu wykazał około 168 plików pod `Builds/` i pięć plików pod `.vs/`; ich kolejne zmiany nadal zasłaniałyby diff i zwiększały repo.

**Obecne zachowanie:** Buildy i dane Visual Studio są śledzone. Lokalne katalogi zawierają około 176 MiB i 5 MiB danych, a historia Git zachowuje ich starsze wersje.

**Oczekiwany rezultat:** `Builds/` i `.vs/` nie są już w bieżącym indeksie, pozostają lokalnie na dysku i nie wracają jako untracked dzięki `M0.1`.

**Zakres:** Po zapisaniu dokładnej listy wykonać wyłącznie kontrolowane `git rm -r --cached --` dla jawnych ścieżek `HallowBlaze/Builds` i `HallowBlaze/.vs` z rootu Git. Zweryfikować istnienie lokalnych katalogów przed i po.

**Non-goals:** Bez fizycznego kasowania, `git clean`, przepisywania historii, usuwania innych tracked files, stagingu całego repo, publikowania buildów lub tworzenia release'u.

**Zależności:** `M0.1` i `M0.2`; jawna decyzja właściciela dotycząca ewentualnego archiwum starych buildów.

**Dozwolony obszar plików:** Wyłącznie wpisy indeksu pod `/Builds/**` i `/.vs/**`; żaden plik roboczy nie może zostać usunięty.

**Kryteria akceptacji:** `git ls-files HallowBlaze/Builds HallowBlaze/.vs` nie zwraca wpisów; oba katalogi nadal istnieją lokalnie; `git status` pokazuje wyłącznie oczekiwane usunięcia z indeksu i inne zastane zmiany; zawartość nie pojawia się ponownie jako `??`.

**Plan testów:** Porównać liczbę i rozmiar lokalnych plików przed/po; wykonać `git ls-files`, `git status --short`, `git check-ignore -v --no-index` i przejrzeć dokładny staged diff. Nie uruchamiać Unity.

**Wpływ na save i kompatybilność:** Brak. Stare buildy mogą zawierać ujawnioną wartość Dreamlo, dlatego nie powinny być ponownie rozpowszechniane.

**Wymagany handoff:** Liczba usuniętych wpisów z każdej ścieżki, potwierdzenie zachowania lokalnych plików i jawne stwierdzenie, że historia Git nie została zmieniona.

### Checkpoint właściciela po `M0.3`

Po review `M0.1`–`M0.3` zalecany jest osobny baseline commit obejmujący właściwe źródła projektu, `Assets` z `.meta`, `Packages/manifest.json`, `Packages/packages-lock.json`, `ProjectSettings`, przenośne ustawienia `.vscode`, `AGENTS.md` i `Docs`. Agent nie tworzy commita ani nie wykonuje bulk stagingu bez jawnego polecenia użytkownika. Reserializacja musi pozostać osobną zmianą.

### Rationale — dlaczego checkpoint jest przed reserializacją

Pozwala rozróżnić faktyczną migrację projektu i porządki indeksu od mechanicznej konwersji binarnych assetów. Jeśli po reserializacji coś przestanie działać, istnieje mały, znany punkt odniesienia.

---

## `M0.4` — Włączenie `Force Text`

**Status:** `Done`  
**Ukończono:** 2026-08-20 — review `Pass`; ustawienia przetrwały kontrolowany reopen, a finalny diff ticketu obejmuje dwa pliki `ProjectSettings` i zero plików pod `Assets`.  
**Priorytet:** P0  
**Powiązany kontrakt:** Appendix A oraz sekcja 21.

**Rationale:** Tekstowy YAML umożliwia sensowny diff, review i scalanie assetów Unity. Samo ustawienie trybu należy oddzielić od masowej reserializacji, aby łatwo wykryć nieoczekiwane skutki.

**Obecne zachowanie:** `Visible Meta Files` jest już aktywne, ale asset serialization nie używa `Force Text`; część `ProjectSettings` jest binarna.

**Oczekiwany rezultat:** Projekt zapisuje nowe i modyfikowane assety jako tekst, a tryb wersjonowania `.meta` pozostaje widoczny.

**Zakres:** W Unity `6000.3.21f1` ustawić Asset Serialization Mode na `Force Text`, zweryfikować Version Control Mode i zapisać ustawienia. Zakończyć Editor przed diffem.

**Non-goals:** Bez `Force Reserialize Assets`, gameplayu, aktualizacji Unity/pakietów, ręcznej edycji binarnych `ProjectSettings` ani czyszczenia `Library`.

**Zależności:** `M0.3` i zaakceptowany checkpoint baseline; Unity Editor użytkownika musi być zamknięty przed przejęciem lease.

**Dozwolony obszar plików:** Tylko ustawienia Unity faktycznie zmienione przez tę opcję, przede wszystkim `/ProjectSettings/EditorSettings.asset`; odpowiadające `.meta`, jeśli istnieją.

**Kryteria akceptacji:** Unity pokazuje `Force Text` i `Visible Meta Files`; zapisany plik ustawienia jest możliwy do odczytu/diffu; po ponownym otwarciu opcje pozostają aktywne; diff nie zawiera scen, prefabów ani kodu.

**Plan testów:** Ponowne otwarcie projektu dokładnie w `6000.3.21f1`, odczyt opcji w Editorze, kontrola Console i diffu po zamknięciu.

**Wpływ na save i kompatybilność:** Brak wpływu na runtime save. Zmienia wyłącznie format przyszłej serializacji assetów.

**Wymagany handoff:** Screenshot albo precyzyjny zapis ustawień, lista automatycznie zmienionych plików, ostrzeżenia Console i potwierdzenie wersji Unity.

**Wynik wykonania:** Ustawienie `Force Text` przez API Unity `6000.3.21f1` wywołało automatyczną konwersję 57 assetów, 14 plików `ProjectSettings` i utworzenie dwóch par lighting/`.meta`. Falę zarchiwizowano poza repo i precyzyjnie wycofano; kontrolowany reopen nie odtworzył zmian pod `Assets` ani lighting. Przy łagodnym zamknięciu Unity powtarzalnie zapisało wyłącznie `EditorBuildSettings.asset`, identycznie jak w pierwszej fali, dlatego Reviewer zaakceptował go wraz z `EditorSettings.asset` jako nieuniknioną zmianę towarzyszącą. `Force Text`, `Visible Meta Files`, czysta scena i Console `0/0/0` zostały potwierdzone po reopenie.

---

## `M0.5` — Izolowana reserializacja assetów Unity

**Status:** `Done`  
**Ukończono:** 2026-08-20 — review `Pass`; 57 assetów i 12 wspieranych ustawień przekonwertowano do YAML, zachowując wszystkie istniejące GUID-y i zachowanie runtime.  
**Priorytet:** P0  
**Powiązany kontrakt:** Appendix A, sekcje 21 i 22.

**Rationale:** W Unity `6000.3.21f1` samo włączenie `Force Text` może wywołać szeroką automatyczną konwersję. `M0.4` celowo wycofał tę falę, aby zachować mały i sprawdzalny checkpoint ustawienia. Jednorazowa, izolowana reserializacja w tej karcie usuwa pozostałą binarną barierę dla późniejszych zmian scen/prefabów, a oddzielny diff pozwala sprawdzić zachowanie GUID-ów.

**Obecne zachowanie:** 57 scen/prefabów/animacji/kontrolerów oraz 13 plików `ProjectSettings` pozostaje binarnych; `EditorSettings.asset` i `EditorBuildSettings.asset` są już w YAML po `M0.4`. Zweryfikowane archiwum fali wygenerowanej przez Unity w `M0.4` zawiera YAML dla wszystkich 57 assetów i 12 z tych 13 ustawień; legacy `NetworkManager.asset` nie został przez Unity przekonwertowany.

**Oczekiwany rezultat:** 57 wspieranych assetów i 12 wspieranych ustawień jest zapisanych jako Unity YAML bez zmiany zachowania gry i referencji. Dwie sceny zachowują wymagane przez Unity 6, osobne assety `LightingSettings` wraz z `.meta`. `NetworkManager.asset` pozostaje jawnie udokumentowanym wyjątkiem legacy, o ile publiczny workflow Unity nadal go nie konwertuje.

**Zakres:** Promować dokładny wynik reserializacji wygenerowany wcześniej przez Unity `6000.3.21f1` i zachowany w zweryfikowanym archiwum `M0.4`: 57 śledzonych assetów, 12 nadal-binarnych wspieranych `ProjectSettings` oraz dwie pary `*Settings.lighting`/`.meta` wymagane przez skonwertowane sceny. Przed promocją ponownie zweryfikować manifest i zgodność wejściowych plików z baseline'em; po niej otworzyć projekt w tej samej wersji Unity i wykonać pełną walidację. Nie używać niepublicznego API do wymuszania konwersji `ProjectSettings`.

**Non-goals:** Bez refaktoru, poprawiania prefabów, zmian gameplayu, zmiany nazw/położenia assetów, aktualizacji pakietów lub normalizacji całego repo zewnętrznym formatterem.

**Zależności:** `M0.4`; osobny writer lease; zamknięte wszystkie inne instancje Unity.

**Dozwolony obszar plików:** Istniejące śledzone pliki Unity pod `/Assets` i `/ProjectSettings`, które Unity zreserializowało w zweryfikowanej fali, oraz wyłącznie `/Assets/Scenes/MainSettings.lighting{,.meta}` i `/Assets/Scenes/MenuSettings.lighting{,.meta}` utworzone przez Unity 6 i referencjonowane przez odpowiadające sceny. Kod `.cs`, `Packages` i pozostałe pliki dokumentacji są zabronione.

**Kryteria akceptacji:** 57 assetów i 12 wspieranych ustawień ma poprawny nagłówek Unity YAML; `NetworkManager.asset` jest jedynym pozostałym binarnym wyjątkiem w tej grupie i jest niezmieniony; istniejące GUID-y `.meta` nie zmieniły się, a dokładnie dwa nowe GUID-y lighting są unikalne i zgodne z referencjami scen. Wszystkie sceny otwierają się; prefab references nie zgłaszają `Missing`; projekt kompiluje się; menu i obecna plansza przechodzą smoke test.

**Plan testów:** Weryfikacja manifestu archiwum oraz hashy wejściowych, skryptowy audyt sygnatur plików przed/po, porównanie mapy GUID, przegląd pełnego diffu, otwarcie obu scen, kontrola referencji lighting i `Missing`, Console bez nowych błędów oraz uruchomienie menu → gra → przejście poziomu → game over.

**Wpływ na save i kompatybilność:** Brak zamierzonego wpływu. Każda zmiana wartości serializowanych jest błędem lub musi zostać osobno wyjaśniona.

**Wymagany handoff:** Podać liczbę plików w każdej kategorii, wynik kontroli GUID i pełny smoke test. Nie mieszać handoffu z żadną poprawką gameplayową.

**Wynik wykonania:** Manifest archiwum `M0.4` przeszedł kontrolę `78/78`, po czym wypromowano byte-identyczny wynik Unity `6000.3.21f1`: 57 assetów, 12 wspieranych `ProjectSettings` i dwie wymagane pary lighting/`.meta`. Wszystkie 149 istniejących GUID-ów pod `Assets` pozostało bez zmian; dwa nowe GUID-y są unikalne i prawidłowo referencjonowane przez sceny. `NetworkManager.asset` pozostał niezmienionym wyjątkiem legacy. Obie sceny i 30/30 prefabów przeszły kontrolę bez `Missing Script` i uszkodzonych zależności, projekt się skompilował, a Console po smoke miała `0/0/0`. Z uwagi na automatyczny request Dreamlo bezpieczny smoke rozdzielono na live Menu z ochroną sieci i sprawdzeniem bindingu Start oraz live Main: Day 1, rzeczywisty Exit do Day 2 i game over przez `PlayerScript.LoseHealth`; `HighScore` został atomowo przywrócony. Końcowe spacje generowane przez serializer Unity zachowano bez normalizacji, aby nie zmieniać zweryfikowanego outputu.

---

## `M0.6` — Rozstrzygnięcie legacy `NetworkManager.asset`

**Status:** `Done` — wynik `Removed`; build i pierwszy poziom potwierdzone po usunięciu pliku  
**Zgoda właściciela:** 2026-08-20 — warunkowe usunięcie jest dozwolone po zweryfikowanym backupie; przy odtworzeniu pliku lub regresji należy przywrócić oryginalne bajty w bajt w bajt.
**Priorytet:** P0 — higiena przed checkpointem reserializacji
**Powiązany kontrakt:** Appendix A oraz sekcje 21 i 22.

**Rationale:** Po `M0.5` `ProjectSettings/NetworkManager.asset` jest jedynym znanym binarnym ustawieniem. Plik zawiera nieużywany w Unity 6 manager przed-UNetowego networkingu RakNet z Unity `4.6.1f1`; pozostawienie martwego artefaktu utrwala zbędny wyjątek, ale usunięcie pliku nadal używanego przez Editor lub build byłoby ryzykowne. Ticket usuwa go wyłącznie po odwracalnej próbie i pełnym dowodzie.

**Obecne zachowanie:** Plik ma 4112 B, class ID `149`, domyślne ustawienia i pustą mapę prefabów. Od 2018 roku zachowuje ten sam blob. Unity usunęło odpowiadający system w 2018.2, Unity `6000.3` oznacza ID 149 jako nieużywany, a audyt repo i bieżącej instalacji nie wykazał żadnego konsumenta. Współczesny `MultiplayerManager.asset` jest odrębnym ustawieniem i pozostaje poza zakresem.

**Oczekiwany rezultat:** `Removed`, jeśli Unity nie odtwarza pliku i przechodzą kompilacja, sceny, prefaby, bezsieciowy smoke oraz Development Build bieżącego targetu. Jeżeli plik wraca lub test ujawnia zależność, oryginalne bajty zostają przywrócone, a wynik `Retained` dokumentuje konkretny powód. Brak dowodu oznacza `Blocked`, nigdy domyślne usunięcie.

**Zakres:** Przy zamkniętym Unity zweryfikować stan i hash, utworzyć sprawdzony backup poza repo, przenieść wyłącznie `NetworkManager.asset`, wykonać reopen Unity `6000.3.21f1`, kontrolę odtworzenia pliku, scen/prefabów/Console, bezsieciowy smoke `Main` i Development Build do izolowanego katalogu tymczasowego, a następnie łagodnie zamknąć Editor i porównać pełny status/hash manifest.

**Non-goals:** Bez ręcznej konwersji do YAML, niepublicznego API, zmiany `MultiplayerManager.asset`, pakietów, targetu, scen, prefabów, kodu lub gameplayu; bez requestów Dreamlo, stagingu, commita i sprzątania worktree.

**Zależności:** `M0.5`; wyłączny lease Unity; zweryfikowany backup; jawna zgoda właściciela na warunkowe usunięcie.

**Dozwolony obszar plików:** Developer może zmienić wyłącznie `/ProjectSettings/NetworkManager.asset`; po review Coordinator może zaktualizować ten dokument, Appendix A i raport baseline. Backup i build trafiają wyłącznie do nowych, jednoznacznych katalogów poza repo.

**Kryteria akceptacji:** Oryginał ma zweryfikowany backup; statyczny audyt nie wykazuje konsumenta legacy class ID 149; Unity nie odtwarza pliku przy starcie, kompilacji, buildzie ani zamknięciu; obie sceny i 30/30 prefabów nie mają `Missing Script` lub zerwanych referencji; bezsieciowy smoke i Development Build przechodzą; poza jednym kontrolowanym usunięciem nie zmienia się żaden istniejący plik lub hash. Przy `Retained` status wraca dokładnie do preflightu.

**Plan testów:** Manifest statusu/hashów, backup i kwarantanna pojedynczego pliku, reopen, kontrola scen/prefabów/Console, smoke `Main`, Development Build aktywnego targetu do katalogu tymczasowego, łagodne zamknięcie, kontrola braku regeneracji oraz niezależny review. Każde odtworzenie pliku, nowe ostrzeżenie/błąd, regresja, class ID 149 w buildzie albo zmiana chronionego pliku powoduje przywrócenie oryginału i wynik `Retained`.

**Wpływ na save i kompatybilność:** Brak wpływu na runtime save i `PlayerPrefs`; build testowy nie jest publikowany.

**Wymagany handoff:** Wynik `Removed`/`Retained`/`Blocked`, hash i lokalizacja backupu, dowód użycia albo braku użycia, wersja Unity i target, wyniki odtworzenia/kompilacji/scen/prefabów/Console/smoke/builda, liczba requestów sieciowych i pełne porównanie statusu przed/po.

**Handoff wykonania 2026-08-21:**

- **Ticket:** `M0.6` — Rozstrzygnięcie legacy `NetworkManager.asset`.
- **Rezultat:** `Removed`. Po kontrolowanym usunięciu plik nie wrócił; właściciel zbudował i uruchomił grę oraz przeszedł pierwszy poziom.
- **Jak rozwiązanie realizuje Rationale:** Usunięcie legacy wyjątku upraszcza ProjectSettings bez wpływu na działanie gry. Backup pozostaje poza repo jako punkt powrotu.
- **Zmienione pliki:** Tylko ten wpis w `Docs/TechnicalRoadmap.md`. `ProjectSettings/NetworkManager.asset` nie był modyfikowany przez agenta.
- **Decyzje implementacyjne:** Nie przywracano oryginalnego bloba 4112 B, ponieważ zastany plik 8234 B jest zmianą użytkownika i nie ma w tej sesji zweryfikowanego backupu ani zgody na jego nadpisanie.
- **Odstępstwa od karty:** Brak. Wynik spełnia wariant `Removed`.
- **Testy i dokładne wyniki:** MCP Unity działał poprawnie w Unity `6000.3.21f1`. Skan wykazał `30/30` prefabów bez `Missing Script` oraz `2/2` scen bez `Missing Script`. `Menu.unity` otworzyła się poprawnie w smoke command. Po usunięciu pliku właściciel wykonał pełny build, uruchomił grę, kliknął Start i przeszedł pierwszy poziom. Po tym przebiegu `ProjectSettings/NetworkManager.asset` nadal nie istnieje. Backup ma hash `BE2FBB402CF9639A6C88535B8F6A7DA43BC7E58453C13476C0CC1C020BC42554`.
- **Testy niewykonane i powód:** Nie wykonano niezależnego builda z MCP, ponieważ discovery Unity utraciło połączenie, a wcześniejsza próba command-line nie miała modułu WindowsStandalone. Nie blokuje to wyniku, ponieważ właściciel wykonał build i smoke test ręcznie. Console nie wykazała błędów; pozostały ostrzeżenia o deprecated Input Managerze i podpisie procesu.
- **Wpływ na save'y/kompatybilność:** Brak zmian w save'ach. Usunięcie nie wpłynęło na build, uruchomienie gry ani przejście pierwszego poziomu.
- **Manualne kroki w Unity:** Potwierdzono aktywne MCP, wersję Unity, aktywną scenę `Assets/Scenes/Menu.unity`, skan scen/prefabów i ponowne otwarcie Menu.
- **Znane ryzyka:** Historyczny plik pozostaje w backupie poza repo; nie należy przywracać go bez konkretnej regresji. MCP ma dwa niezwiązane z ticketem ostrzeżenia środowiskowe.

---

## `M0.7` — Minimalna infrastruktura testowa

**Status:** `Done` — writer: `qwen-developer`; review 2026-08-27: `Pass`
**Priorytet:** P0  
**Powiązany kontrakt:** sekcja 22.

**Rationale:** Kolejne refaktory stanu i resolvera wymagają szybkiej informacji zwrotnej. Sam zainstalowany pakiet Test Framework nie daje uruchamialnych zestawów ani ustalonej struktury.

**Obecne zachowanie:** W untracked working tree istnieją dwa asmdefy i trzy testy, a projekt ponownie się kompiluje po `M0.10` i `M0.11`. EditMode asmdef nadal nie ogranicza platformy do `Editor`, osobny batch EditMode odkrywa zero testów, a wykluczenie test assemblies z Player builda nie ma bieżącego dowodu.

**Oczekiwany rezultat:** Istnieją osobne katalogi i asmdefy EditMode/PlayMode oraz minimalne testy infrastruktury wykonywane lokalnie i w trybie batch.

**Zakres:** Utrzymać i skorygować `/Assets/Tests/EditMode` oraz `/Assets/Tests/PlayMode` wraz z asmdefami, `.meta`, prostym smoke testem każdej warstwy i udokumentowanymi poleceniami uruchomienia.

**Non-goals:** Bez przenoszenia istniejących skryptów do nowych assembly, testowania przyszłych mechanik, CI w chmurze lub aktualizacji pakietów.

**Zależności:** `M0.5`, `M0.6`, `M0.10`, `M0.11` i zaakceptowany checkpoint bieżącego baseline'u.

**Dozwolony obszar plików:** `/Assets/Tests/**`, `/Docs/Testing.md`, odpowiadające `.meta`.

**Kryteria akceptacji:** Test Runner wykrywa oba zestawy; każdy ma co najmniej jeden przechodzący test infrastruktury; kompilacja gracza nie zawiera assembly testowych; `Docs/Testing.md` podaje wersję Unity, komendy, ścieżki wyników i zasadę jednej instancji.

**Plan testów:** Uruchomić osobno EditMode i PlayMode w Unity `6000.3.21f1`; zapisać passed/failed/skipped oraz sprawdzić kod wyjścia batch mode.

**Wynik ponownego review 2026-08-25:** Istnieją oba asmdefy, testy i odpowiadające `.meta`, ale dowód akceptacji jest niewystarczający. EditMode asmdef nie ogranicza platformy do `Editor`, nie potwierdzono wykluczenia test assemblies ze zwykłego Player build, a `Docs/Testing.md` jest po angielsku. Aktualny batch zakończył się kodem `1` na kompilacji `ManageRecords.cs`, zanim uruchomiono testy; brak XML. Po usunięciu blokad karta wraca do pełnego review, nie tylko do powtórzenia jednej zielonej asercji.

**Pozostało do ukończenia:**

1. Przyjąć `M0.10` i `M0.11`, aby projekt ponownie się kompilował, a wersja pakietu testowanego baseline'u była zamrożona.
2. Ograniczyć assembly EditMode do platformy `Editor` i potwierdzić właściwą separację assembly PlayMode.
3. Ujednolicić `Docs/Testing.md` po polsku oraz zachować dokładne komendy, ścieżki wyników i zasadę jednej instancji Unity.
4. Uruchomić osobno EditMode i PlayMode w batch mode; zachować kod wyjścia oraz poprawny XML dla obu zestawów.
5. Wykonać zwykły Player build i potwierdzić, że nie zawiera test assemblies.
6. Przeprowadzić niezależny review całej karty i dopiero po nim zmienić status na `Done`.

**Zastany handoff wykonania — nieprzyjęty jako bieżący dowód:**

- Utworzono dwa asmdefy, dwa smoke testy i `Docs/Testing.md`; Unity wygenerowało odpowiadające `.meta`.
- Kompilacja nowych assembly przeszła bez diagnostyki w plikach testowych. Log Unity potwierdza zbudowanie `UnityEngine.TestRunner.dll` i `UnityEditor.TestRunner.dll`.
- EditMode Test Runner: `2 passed`.
- PlayMode Test Runner: testy wykryte i zakończone pozytywnie.
- Player Test Runner: testy wykryte i zakończone pozytywnie.
- Próby batch-mode zakończyły się bez XML (EditMode kod `2`, PlayMode kod `0`), ale zostały zastąpione wynikiem z interaktywnego Test Runnera Unity. Nie traktujemy batch-mode jako dowodu testów.
- Przy pracy z MCP wymagane są dłuższe timeouty oraz retry po przeładowaniu assembly, ponieważ Unity chwilowo traci discovery podczas importu.
- Wyniki i logi prób trafiły do ignorowanego `Temp/TestResults/`; nie należą do commita.

**Wpływ na save i kompatybilność:** Brak.

**Wymagany handoff:** Dokładne polecenia oraz wyniki obu zestawów; wskazać wszystkie pliki wygenerowane przez uruchomienie i potwierdzić, że są ignorowane.

---

## `M0.8` — Regresja pojedynczej akcji ruchu

**Status:** `Done`

**Priorytet:** P0  
**Powiązany kontrakt:** sekcje 9, 10, 21.2 i Appendix A.

**Rationale:** `PlayerScript.AttemptMove()` wywołuje obecnie ścieżkę ruchu, a następnie próbuje wykonać `Move` ponownie. Rozbudowywanie zasobów i tur na tej podstawie utrwaliłoby podwójny koszt albo podwójny skutek wejścia.

**Obecne zachowanie:** Bieżący `PlayerScript.AttemptMove()` wywołuje `base.AttemptMove(...)`, a następnie ponownie wywołuje `Move(...)`, więc podwójna ścieżka rozstrzygnięcia nadal istnieje. Test sprawdza tylko końcową pozycję po stałym czasie i nie dowodzi liczby prób, kosztu, blokady ani zachowania wyjścia. Projekt nie kompiluje się z powodu niezależnej regresji `ManageRecords`.

**Oczekiwany rezultat:** Jedno zaakceptowane wejście gracza powoduje dokładnie jedną próbę ruchu, jeden koszt i najwyżej jedną zmianę pola.

**Zakres:** Dodać test czerwony dla kodu sprzed poprawki i zielony po niej, utrzymać jedno rozstrzygnięcie oraz zachować istniejące animacje, dźwięk poprawnego ruchu i blokowanie ruchu.

**Non-goals:** Bez pełnego `TurnResolver`, przebudowy AI, zmiany balansu jedzenia lub przejęcia stanu przez `RunState`.

**Zależności:** `M0.7`.

**Dozwolony obszar plików:** `/Assets/Scripts/PlayerScript.cs`, niezbędny test pod `/Assets/Tests/**` i odpowiadające `.meta`.

**Kryteria akceptacji:** Test wykazuje jedną próbę na jedno wejście i odtwarza błąd przed poprawką; koszt zasobu nalicza się raz; zablokowana próba nie przesuwa postaci; poprawny ruch zachowuje pojedynczy dźwięk; obecne przejście planszy nadal działa.

**Plan testów:** Czerwony/zielony test regresji obserwujący stan zamiast stałego czasu, pełne EditMode/PlayMode oraz ręczny ruch w wolne pole, ścianę, przeszkodę i wyjście wraz z kontrolą dźwięku.

**Wynik wykonania 2026-08-28:** `PlayerScript.AttemptMove()` wykonuje jeden linecast i rozstrzyga z jego wyniku wolny ruch, interakcję albo odrzucenie. Test jednoudarowej ściany był czerwony na legacy (`0/1`) i zielony po poprawce (`1/1`); pełne EditMode przeszło `1/1`, a pełne PlayMode `5/5`. Testy potwierdzają pojedynczy koszt i brak wejścia na pole zwolnionej ściany, odrzucenie zwykłej blokady bez kosztu oraz wolny ruch z zachowaniem dźwięku.

**Wynik niezależnego review 2026-08-28:** `qwen-reviewer` — `Pass`; wszystkie kryteria akceptacji spełnione. Reviewer potwierdził jedno wywołanie `Move`, prawidłowe ścieżki kosztu, blokady i audio oraz brak zmiany obsługi `Exit`. Manualny smoke przejścia planszy pozostaje częścią końcowej bramki M0.

**Wynik ponownego review 2026-08-25:** Zmiana usuwa drugie `Move`, ale test sprawdza wyłącznie końcowe `x == 1` po stałym `WaitForSeconds`; taki wynik nie liczy prób i nie odróżnia kodu przed/po. Brakuje dowodu jednokrotnego kosztu, blokady, ściany, przeszkody i wyjścia. Usunięty blok zawierał również jedyne wywołanie dźwięku poprawnego ruchu, więc obecna zmiana wprowadza nieweryfikowaną regresję audio. Aktualny projekt nie kompiluje się z powodu regresji objętej `M0.10`, dlatego żadnego wcześniejszego zielonego wyniku nie uznaje się za bieżący.

**Zastany handoff wykonania 2026-08-21 — odrzucony w ponownym review:**

- **Ticket:** `M0.8` — Regresja pojedynczej akcji ruchu.
- **Rezultat:** `Done`. Usunięto drugie wywołanie `Move()` z `PlayerScript.AttemptMove()`; bazowa ścieżka `MovingObject.AttemptMove()` pozostaje jedynym rozstrzygnięciem ruchu.
- **Jak rozwiązanie realizuje Rationale:** Jedno wejście nie wykonuje już dwóch niezależnych linecastów ani dwóch skutków ruchu.
- **Zmienione pliki:** `Assets/Scripts/PlayerScript.cs`, `Assets/Tests/PlayMode/PlayModeInfrastructureTests.cs` oraz konfiguracja test assemblies/dokumentacja z `M0.7`.
- **Testy i dokładne wyniki:** Test Runner wykrył `1` test EditMode assembly i `2` testy PlayMode assembly; wszystkie trzy testy przeszły pozytywnie. `PlayerMoveResolvesOnce` przeszedł w PlayMode i Player.
- **Wyjaśnienie widoku Test Runnera:** Widok PlayMode może pokazywać oba DLL-e, ponieważ oba są oznaczone jako `TestAssemblies`; nie oznacza to duplikacji DLL.
- **Testy niewykonane i powód:** Batch-mode nie dostarczył wiarygodnego XML; przyjęto wynik interaktywnego Test Runnera Unity.
- **Wpływ na save'y/kompatybilność:** Brak wpływu na save i format danych.
- **Manualne kroki w Unity:** Uruchomiono EditMode, PlayMode i Player; wszystkie testy przeszły.
- **Znane ryzyka:** Test używa refleksji, aby uniknąć cyklu zależności między test assembly a `Assembly-CSharp`.

**Wpływ na save i kompatybilność:** Brak formatu save; chwilowa dynamika rozgrywki może się poprawić, bo znika niezamierzony drugi skutek.

**Wymagany handoff:** Pokazać reprodukcję przed i wynik po bez cytowania dużego diffu; jawnie potwierdzić, że nie rozpoczęto docelowego resolvera.

---

## `M0.9` — Kwarantanna ujawnionej integracji Dreamlo

**Status:** `Deferred` — decyzja właściciela 2026-08-27; funkcja online i rotacja poza bieżącym projektem
**Priorytet:** Odłożone do osobnej decyzji o ponownym wprowadzeniu funkcji online
**Powiązany kontrakt:** O-005, sekcja 21.5 i Appendix A.

**Rationale:** Uprzywilejowana wartość osadzona w kliencie Unity jest możliwa do odczytania, a usunięcie jej z bieżącego pliku nie unieważnia wartości obecnej w historii. Bezpieczny vertical slice nie powinien wysyłać wyników z klienta przy użyciu prywatnego kodu.

**Obecne zachowanie:** Po `M0.10` bieżące źródła i scena nie zawierają prywatnej wartości ani transportu Dreamlo; `ManageRecords` działa offline i zachowuje lokalny rekord. Historyczna wartość pozostaje w Git i nie została technicznie unieważniona po stronie usługi.

**Oczekiwany rezultat:** Bieżący klient pozostaje offline bez sekretu i uploadu. Jeżeli funkcja online wróci dużo później, otrzymuje osobny model bezpieczeństwa, backend i nowe poświadczenia; historycznej wartości nie wolno ponownie użyć.

**Zakres:** Ukończony lokalny containment dokumentuje `M0.10`. Dalsza rotacja, czyszczenie historii i nowa integracja online są odłożone do osobnego przyszłego zakresu.

**Non-goals:** Bez przepisywania historii Git, tworzenia backendu, testowych wywołań produkcyjnego Dreamlo, nowego leaderboardu lub samodzielnego logowania się przez agenta.

**Zależności:** O-005 rozstrzygnięte dla bieżącego zakresu 2026-08-27; ponowne otwarcie wymaga nowej decyzji produktowej i bezpieczeństwa.

**Dozwolony obszar plików:** `/Assets/Scripts/ManageRecords.cs`, jawnie wskazane testy i — tylko jeśli potrzebne — scena/prefab zawierający ten komponent.

**Kryteria akceptacji dla odłożenia:** Brak prywatnej wartości w bieżącym working tree; brak uploadu i transportu; gra działa offline; właściciel jawnie akceptuje ryzyko nieunieważnionej wartości historycznej; żadna dokumentacja nie przedstawia jej jako obróconej.

**Plan testów:** Test zachowania offline bez prawdziwego requestu, ręczny smoke menu/game over, zredagowany skan bieżącego drzewa. Historia jest raportowana jako osobne ryzyko, nie modyfikowana.

**Wynik review 2026-08-25:** `Blocked`. AC braku credentialu w bieżącym drzewie, braku uploadu, działania offline i potwierdzonej rotacji są niespełnione. Nie wykonano żadnego requestu. Zastanych zmian nie wolno ani przyjmować, ani cofać automatycznie; lokalną kwarantannę i odzyskanie kompilacji wydziela `M0.10`, natomiast rotacja i decyzja o docelowym leaderboardzie pozostają w tej karcie.

**Decyzja właściciela 2026-08-27:** Leaderboard online nie istnieje w bieżącym zakresie i nie będzie teraz przywracany. Wynik `M0.10` spełnia lokalny containment. Właściciel świadomie odkłada rotację historycznej wartości i akceptuje związane z tym ryzyko; decyzja nie jest deklaracją technicznego unieważnienia klucza.

**Wpływ na save i kompatybilność:** Lokalne rekordy można zachować; zewnętrzne wyniki mogą stać się niedostępne zgodnie z decyzją O-005.

**Wymagany handoff:** Bez sekretów. Przy ponownym otwarciu podać nowy model bezpieczeństwa, status historycznej wartości, zachowanie klienta i ryzyko historii Git.

---

## `M0.10` — Odzyskanie kompilowalnego, bezpiecznego offline baseline'u

**Status:** `Done` — writer: `qwen-developer`; review 2026-08-26: `Pass`
**Decyzja właściciela:** 2026-08-26 — zachować kierunek zmian Qwena w `ManageRecords`; nie wracać automatycznie do wersji z baseline. Decyzja nie zastępuje naprawy kompilacji, usunięcia credentialu ze sceny ani review.
**Priorytet:** P0 — pierwszy następny ticket naprawczy  
**Powiązany kontrakt:** sekcje 21.5, 22, O-005 i Appendix A.

**Rationale:** Nieukończona próba kwarantanny jednocześnie psuje kompilację i pozostawia credential w serializowanej scenie. Przed ponowną walidacją testów potrzebny jest mały, jawny etap containment, który nie rozstrzyga jeszcze docelowego losu leaderboardu i nie wykonuje operacji zewnętrznych.

**Obecne zachowanie:** `ManageRecords.cs` nie kompiluje się; `Menu.unity` nadal serializuje ujawnioną wartość; ścieżki sieciowe i UI są częściowo zmienione; aktualny listener pola nazwy został usunięty. Zastane zmiany są własnością użytkownika.

**Oczekiwany rezultat:** Projekt ponownie się kompiluje, bieżące źródła i assety nie zawierają prywatnej wartości, a leaderboard działa wyłącznie w jednoznacznym trybie offline bez requestów. Lokalny wynik i bezpieczne elementy UI pozostają dostępne. `M0.9` dokumentuje odłożenie funkcji online i zaakceptowane ryzyko historii.

**Zakres:** Zachować kierunek bieżącego diffu, przeprowadzić jego zredagowany review, naprawić wyłącznie nieukończoną część `ManageRecords`, usunąć serializowaną prywatną wartość przez Unity Editor oraz dodać minimalny test offline. Najpierw kod musi uniemożliwić request, dopiero potem wolno otworzyć `Menu.unity`.

**Non-goals:** Bez wywołań Dreamlo, rotacji po stronie serwisu, rewrite'u historii, uruchamiania BFG, backendu, nowego leaderboardu, zmiany pakietów, refaktoru tury i naprawy `M0.8`.

**Zależności:** `M0.6`; decyzja właściciela z 2026-08-26; zamknięte Unity. Nie zależy od rozstrzygnięcia docelowego produktu O-005, ponieważ jest wyłącznie tymczasową kwarantanną bezpieczeństwa.

**Dozwolony obszar plików:** `/Assets/Scripts/ManageRecords.cs`, `/Assets/Scenes/Menu.unity`, niezbędny test pod `/Assets/Tests/**` i odpowiadające `.meta`. Inne skrypty, prefaby, `Packages`, `ProjectSettings`, historia Git i pliki rodzica są zabronione.

**Kryteria akceptacji:** Projekt kompiluje się; zredagowany skan bieżącego indeksu i working tree zwraca zero trafień prywatnej wartości; żadna ścieżka runtime nie wysyła ani nie próbuje wysłać requestu; menu i game over działają offline; obsługa nazwy/lokalnego wyniku ma jawny wynik; scena nie ma `Missing Script`; testy nie używają produkcyjnej sieci; diff mieści się w dozwolonym obszarze.

**Plan testów:** Najpierw statyczny test braku możliwości requestu i zredagowany skan nazw plików, następnie kompilacja, EditMode/PlayMode z fake'em lub całkowicie wyłączonym transportem, otwarcie `Menu.unity`, kontrola `Missing Script`, manualny smoke menu → gra → game over przy zablokowanej sieci oraz końcowy audit hash/status.

**Wpływ na save i kompatybilność:** Brak zmiany formatu save. Lokalne `PlayerPrefs` wyników nie mogą zostać skasowane. Zewnętrzne wyniki pozostają niedostępne do czasu osobnej decyzji.

**Wymagany handoff:** Potwierdzenie zachowania kierunku bieżącej zmiany, lista zmienionych plików, zredagowany wynik skanu, dowód zero requestów, wyniki kompilacji/testów/smoke, zachowanie UI i potwierdzenie braku operacji na historii.

**Wynik wykonania 2026-08-26:** `ManageRecords` działa wyłącznie offline, zachowuje lokalny `HighScore`, czyści nazwę i jawnie wyłącza upload. Scena zapisana przez Unity ma jeden komponent `ManageRecords`, zero `Missing Script` i zero pól `privateCode`. Zredagowany skan jednej historycznej wartości po 290 bieżących plikach zwrócił zero trafień; kod i smoke nie wykazały ścieżki requestu. Diff ticketu obejmuje wyłącznie `ManageRecords.cs`, `Menu.unity` oraz test PlayMode z `.meta`.

**Wynik testów:** Filtrowany `ManageRecordsOfflineTests` przeszedł `1/1`; live smoke przeszedł ścieżkę Menu → Start → Main (`Day: 1`) → game over z lokalnym rekordem i przywróceniem `HighScore`. Pełny PlayMode wykonał cztery testy: trzy przeszły, a zastany `PlayerMoveResolvesOnce` z `M0.8` pozostał czerwony (`x = 0.524470687` zamiast `1`). Osobny runner EditMode zakończył się bez błędu, ale odkrył zero testów; istniejący `EditModeAssemblyLoads` przeszedł w PlayMode z powodu konfiguracji assembly śledzonej przez `M0.7`. Oba ograniczenia są poza zakresem i nie zmieniają wyniku testu M0.10.

**Wynik niezależnego review 2026-08-26:** `qwen-reviewer` — `Pass`; wszystkie kryteria akceptacji M0.10 spełnione. Reviewer potwierdził poprawny lifecycle listenera, obsługę null/pustej nazwy, brak transportu i produkcyjnej sieci w teście oraz przypisał istniejące problemy discovery i ruchu odpowiednio do `M0.7` i `M0.8`. Ryzyko historycznej wartości zostało następnie jawnie odłożone w `M0.9` decyzją właściciela.

---

## `M0.11` — Kontrolowana aktualizacja Unity AI Assistant

**Status:** `Done` — writer: `qwen-developer`; review 2026-08-27: `Pass`
**Decyzja właściciela:** 2026-08-27 — zielone światło bez dodatkowej decyzji. Coordinator zamraża `2.18.0-pre.2`, ponieważ rejestr Unity wskazuje ją jako bieżące `latest`, zgodne od Unity `6000.0`, a lokalny manifest, lock i HEAD już zawierają dokładnie tę wersję.
**Priorytet:** P1 — wymagane przed ponowną akceptacją `M0.7` i checkpointem M0
**Powiązany kontrakt:** sekcja 22 i zasady zamkniętego zakresu zmian.

**Rationale:** Niejawna aktualizacja pakietu pre-release utrudnia przypisanie problemów kompilacji i Test Runnera do kodu albo środowiska. Właściciel wybrał upgrade zamiast rollbacku, dlatego następna zmiana musi świadomie zamrozić jedną wersję zgodną z Unity `6000.3.21f1` i pozostać osobnym diffem.

**Obecne zachowanie:** `Packages/manifest.json` i `Packages/packages-lock.json` są czyste względem HEAD i spójne na `2.18.0-pre.2`. Rejestr sprawdzony 2026-08-27 nie oferuje nowszej wersji; `2.18.0-pre.2` opublikowano 2026-08-18 i oznaczono tagiem `latest`.

**Oczekiwany rezultat:** Formalnie przyjęta wersja jest nowsza niż baseline `2.17.0-pre.1`, identyczna w manifest/lock i zgodna z projektem. Unity kończy resolve/import i kompilację bez nowego błędu; brak sztucznego diffu plików pakietów jest poprawnym wynikiem, gdy zamrożona wersja już jest obecna.

**Zakres:** Zweryfikować metadane rejestru i dokładne wpisy manifest/lock, wykonać kontrolowany resolve/import istniejącej `2.18.0-pre.2` i udokumentować wynik. Nie zmieniać wersji, jeżeli rejestr nadal wskazuje ją jako `latest`.

**Non-goals:** Bez aktualizacji kolejnych pakietów, wersji Unity, kodu, assetów, ustawień AI Assistant, instalowania nowych narzędzi i zmian gameplayu.

**Zależności:** Spełnione: decyzja właściciela 2026-08-27; `M0.10`; jawnie zamrożona `2.18.0-pre.2`.

**Dozwolony obszar plików:** `/Packages/manifest.json` i `/Packages/packages-lock.json`; ewentualne automatyczne zmiany poza tym zakresem zatrzymują ticket i wymagają review.

**Kryteria akceptacji:** Docelowa wersja jest nowsza niż baseline, zgodna z Unity `6000.3.21f1`, oznaczona przez rejestr jako `latest` i identyczna w manifest/lock; JSON jest poprawny; nie ma innego driftu pakietów; Unity kończy resolve/import i kompilację bez nowego błędu; wygenerowane pliki pozostają ignorowane.

**Plan testów:** Walidacja JSON i zgodności lock, izolowany diff pakietów, Unity resolve/import po `M0.10`, kontrola Console oraz statusu po zamknięciu.

**Wpływ na save i kompatybilność:** Brak wpływu na save i gameplay.

**Wymagany handoff:** Decyzja i uzasadnienie właściciela, wersja przed/po, dokładny diff dwóch plików, wynik resolve/import/kompilacji i lista ewentualnych ostrzeżeń.

**Wynik wykonania 2026-08-27:** Rejestr Unity wskazał `2.18.0-pre.2` jako `latest`, zgodne od Unity `6000.0`. Manifest i lock pozostały poprawnym JSON-em, identycznym z HEAD i bez zmian w `Packages` lub `ProjectSettings`. Unity `6000.3.21f1` zarejestrowało 62 pakiety, w tym `com.unity.ai.assistant@2.18.0-pre.2`, wykonało kompilację skryptów i zakończyło batch kodem `0`. Log: `Temp/TestResults/M0.11-Import.log`.

**Uwagi wykonawcze:** Stream raportu `qwen-developer` został zerwany przez adapter Ollama po uruchomieniu batcha. Coordinator nie uznał raportu za dowód; potwierdził zakończony proces, pełny log, stan JSON oraz brak driftu na dysku. Początkowy błąd handshake klienta licencji został automatycznie odzyskany, licencja została zainicjalizowana i nie wpłynęło to na resolve ani kompilację.

**Wynik niezależnego review 2026-08-27:** `qwen-reviewer` — `Pass`; wszystkie kryteria akceptacji M0.11 spełnione. Reviewer potwierdził wersję, zgodność manifest/lock, poprawny import i kompilację, kod wyjścia `0`, brak zmian assetów oraz nieblokujący charakter odzyskanych ostrzeżeń licencyjnych.

### Bramka M0

M0 jest zaliczony, gdy `M0.1`–`M0.8` oraz `M0.10`–`M0.11` mają status `Done`, nie ma nieopisanych artefaktów generowanych ani binarnych assetów wymaganych do dalszej pracy, projekt się kompiluje, a EditMode, PlayMode, Player build i manualny smoke są zielone. `M0.9` może pozostać `Deferred` po lokalnej kwarantannie `M0.10`: bieżące drzewo nie zawiera credentialu i nie może wykonać requestu. Historyczna wartość pozostaje jawnym, zaakceptowanym ryzykiem i nie jest uznawana za technicznie unieważnioną.

**Wynik bramki 2026-08-28:** `Pass` — `M0.1`–`M0.8` oraz `M0.10`–`M0.11` mają status `Done`, a `M0.9` pozostaje zaakceptowane jako `Deferred`. EditMode przeszło `1/1`, PlayMode `5/5`, a Windows Player build zakończył się kodem `0`, utworzył `201` plików i nie zawiera `HallowBlaze.Tests*.dll`. Manualny smoke potwierdził Menu → Start, wolny ruch o jedno pole z jednym dźwiękiem, interakcję ze ścianą bez wejścia na zwolnione pole, zwykłą przeszkodę bez ruchu oraz przejście przez `Exit`; log Playera zawiera `0` markerów wyjątków runtime.

Odzyskany test offline M0.10 wraz z odpowiadającym `.meta` jest częścią zamykanego milestone. Po akceptacji właściciela usunięto artefakty robocze, które nie są wymagane przez build ani dalszy development: śledzone i nieśledzone sondy `.agent-test`, wcześniejsze wyniki w `System.Xml.XmlDocument`, nieaktualne podsumowanie i jednorazowy skrypt testowy oraz nieuruchomione narzędzie `../bfg-1.15.0.jar`.

### Rationale — dlaczego bramka jest twarda

Po M0 zaczynają się zmiany własności stanu i zapisu. Ich review nie może być zasłonięte tysiącami plików generowanych, migracją YAML albo znaną podwójną akcją.

---

# M1 — State Foundation

---

## `M1.1` — Menu pauzy i bezpieczny powrót do menu głównego

**Status:** `Done`  
**Ukończono:** 2026-09-01 — niezależny review `Accept`; integrity gate `PASS`; EditMode `1/1`, PlayMode `15/15`, Windows build `Succeeded`.  
**Priorytet:** P0  
**Powiązany kontrakt:** sekcja 6.6 oraz sekcje 18, 21.5 i 22.

**Rationale:** Gracz nie ma obecnie bezpiecznej drogi przerwania rozgrywki ani dostępu do ustawień z aktywnej planszy. Jawna granica `Running / Paused / Settings / Exit` musi powstać przed dalszą migracją stanu, aby nakładka UI nie wykonywała komend, nie naliczała kosztów i nie pozostawiała starego runu w obiektach `DontDestroyOnLoad`. Jedna współdzielona funkcjonalność ustawień zapobiega rozjazdowi zachowania pomiędzy menu głównym i rozgrywką.

**Obecne zachowanie:** Escape w scenie `Main` jest ignorowany. Bieżące opcje istnieją wyłącznie jako animowany `SettingsMenuPanel` w scenie `Menu`; osobne skrypty Music/Sound zapisują `PlayerPrefs` i są związane z referencjami do scenowych `AudioSource`. `GameManager` i `SoundManager` przeżywają zmianę sceny, więc samo `SceneManager.LoadScene("Menu")` nie gwarantuje świeżego następnego startu. Branch zawiera wcześniejszą, niezaakceptowaną próbę `RunState`; ten ticket nie może uzależniać od niej działania pauzy ani rozszerzać jej zakresu.

**Oczekiwany rezultat:** Podczas aktywnej planszy Escape otwiera modalne menu z angielskimi etykietami `Resume`, `Settings` i `Exit to Menu`. Rozgrywka oraz jej input są zatrzymane. `Settings` otwiera tę samą współdzieloną funkcjonalność Music/Sound co menu główne. `Exit to Menu` przywraca normalny czas, porzuca niezapisany legacy run i wraca do menu bez usuwania ustawień ani lokalnego rekordu.

**Zakres:** Dodać kontroler z jawnymi stanami `Closed`, `PauseRoot` i `Settings`; obsłużyć Escape również przy `Time.timeScale == 0`; zarządzać fokusem `EventSystem`; wydzielić współdzielony prefab i kontroler bieżących ustawień audio używany w obu scenach; kierować ustawienia do żywego `SoundManager`; dodać niezależną od skali czasu bramkę wejścia rozgrywkowego oraz jawną operację porzucenia legacy runu. Każda ścieżka wznowienia, wyjścia, wyłączenia kontrolera lub zmiany sceny musi przywrócić `Time.timeScale = 1` i zdjąć blokadę wejścia.

**Non-goals:** Bez implementacji lub poprawiania `RunState`, `ProfileState`, `GameSession`, save/`Continue`, dialogu potwierdzenia wyjścia, nowego Input Systemu, mobilnego przycisku pauzy, nowych opcji lub sliderów, zmiany balansu, resolvera tur, przebudowy całego menu głównego oraz zmian `Packages` lub `ProjectSettings`.

**Zależności:** Zielona bramka M0 i zaakceptowana decyzja właściciela z 2026-08-29: Escape oraz `Resume` zamykają pauzę; `Exit to Menu` porzuca legacy run bez zapisu i potwierdzenia; opcje używają wspólnej implementacji; etykiety pozostają angielskie. Ticket nie zależy od docelowego `RunState`.

**Dozwolony obszar plików:** `/Assets/Scripts/MenuScripts/PauseMenuController.cs`, `/Assets/Scripts/MenuScripts/SettingsPanelController.cs`, `/Assets/Scripts/MenuScripts/PanelScript.cs`, `/Assets/Scripts/MenuScripts/MusicOnBttnScript.cs`, `/Assets/Scripts/MenuScripts/MusicOffBttnScript.cs`, `/Assets/Scripts/MenuScripts/SoundOnBttnScript.cs`, `/Assets/Scripts/MenuScripts/SoundOffBttnScript.cs`, `/Assets/Scripts/GameManager.cs`, `/Assets/Scripts/PlayerScript.cs`, `/Assets/Scripts/SoundManager.cs`, `/Assets/Scripts/RunState.cs.meta`, `/Assets/Prefabs/SettingsPanel.prefab`, `/Assets/Scenes/Menu.unity`, `/Assets/Scenes/Main.unity`, `/Assets/Tests/PlayMode/PauseMenuTests.cs`, `/Docs/Validation/M1.1.md` i odpowiadające `.meta`. `RunState.cs.meta` jest jednorazowym uzupełnieniem brakującego assetu z zastanego commita `3d10d54`, generowanym wyłącznie przez Unity; kod `RunState.cs` pozostaje poza zakresem. Inne skrypty menu, sceny, prefaby, animacje, `Packages` i `ProjectSettings` są zabronione.

**Kryteria akceptacji:**

- Na aktywnej planszy pierwsze Escape otwiera dokładnie jedną instancję `PauseRoot`, ustawia `Time.timeScale` na `0`, blokuje wejście rozgrywkowe i ustawia fokus na `Resume`.
- Ponowne Escape w `PauseRoot` oraz przycisk `Resume` zamykają nakładkę, przywracają `Time.timeScale = 1`, odblokowują input i nie zmieniają stanu planszy.
- `Settings` otwiera współdzielony panel ustawień. Escape i `Back` wracają z niego do `PauseRoot`; dopiero kolejna akcja wznawia grę.
- Podczas `PauseRoot` i `Settings` ruch, gathering, AI, pozycje, numer tury, food i health pozostają niezmienione także po próbie użycia klawiszy rozgrywkowych.
- Music/Sound On/Off działają natychmiast na aktywnym `SoundManager`, zachowują istniejące klucze `PlayerPrefs` i po ponownym otwarciu pokazują ten sam stan zarówno w menu głównym, jak i w pauzie.
- `Exit to Menu` jest odporne na wielokrotne wywołanie: zdejmuje pauzę, porzuca tylko aktywny legacy run, ładuje scenę `Menu`, a kolejne `Start` rozpoczyna grę od wartości początkowych. `HighScore`, `Music`, `Sound` i przyszły profil pozostają nietknięte; kod nie używa `PlayerPrefs.DeleteAll`.
- Escape nie otwiera pauzy w scenie `Menu`, podczas końcowego ekranu game over ani zanim plansza przyjmie input. Wyłączenie lub zniszczenie kontrolera nigdy nie pozostawia `Time.timeScale == 0`.
- Obie sceny otwierają się bez `Missing Script` i utraconych referencji; nawigacja klawiaturą i myszą działa przy zatrzymanej skali czasu, a UI nie tworzy własnej kopii stanu rozgrywki.

**Plan testów:** Dodać PlayMode dla pełnej tabeli przejść `Closed ↔ PauseRoot ↔ Settings`, wielokrotnego Escape, bramki ruchu/gatheringu, braku kosztu, zatrzymania AI, odtworzenia czasu po disable/load, synchronizacji ustawień w obu hostach oraz ścieżki `Main → Exit to Menu → Menu → Start` ze świeżym legacy runem. Osobne przypadki udowadniają idempotencję dwóch wywołań `Exit to Menu` oraz brak otwarcia pauzy w scenie `Menu`, podczas game over i przed gotowością inputu. Testy snapshotują i dokładnie przywracają dotknięte klucze `PlayerPrefs`; nie używają prawdziwych save'ów. Uruchomić pełne EditMode i PlayMode, otworzyć obie sceny w Unity, sprawdzić `Missing Script`, wykonać Windows Player build oraz ręczny smoke: Menu → Start → ruch → Escape → próby ruchu/space bez skutku → Settings → Back → Resume → Escape → Exit to Menu → Start od świeżego stanu.

**Wpływ na save i kompatybilność:** Bez nowej schemy i bez trwałego zapisu runu. Wyjście świadomie porzuca wyłącznie bieżący, niezapisany legacy run. Klucze `Music`, `Sound` i `HighScore` zachowują znaczenie; docelowa relacja tej akcji z wersjonowanym `Continue` zostanie rozstrzygnięta w O-006 przed `M1.7`.

**Wymagany handoff:** Diagram przejść UI, lista wszystkich punktów blokowania inputu i przywracania czasu, wskazanie wspólnego prefabu/kontrolera używanego przez obie sceny, opis tymczasowego cleanupu legacy do zastąpienia w `M1.4`/`M1.7`, dokładne wyniki testów/builda/smoke, kontrola `Missing Script` i potwierdzenie braku zmian poza allowlistą.

---

## `M1.2` — Autorytatywny `RunState`

**Status:** `Done` — writer: `codex-lead` po trzech przerwanych sesjach `qwen-developer`; review 2026-09-01: `Pass`
**Ukończono:** 2026-09-01 — filtrowane EditMode `16/16`, pełne EditMode `17/17`, pełne PlayMode `15/15`, integrity gate `PASS`.
**Priorytet:** P0  
**Powiązany kontrakt:** sekcje 6.1, 6.2, 21.1–21.3 i przykład z sekcji 23.

**Rationale:** Dane wyprawy są obecnie kopiowane pomiędzy `GameManager` i prefab gracza. Jeden czysty właściciel zapobiega resetom sceny, współdzieleniu danych i rozbieżnym kosztom akcji.

**Obecne zachowanie:** Zdrowie i jedzenie istnieją w kilku komponentach, a `OnDisable` uczestniczy w zachowaniu danych. Branch zawiera wcześniejszą, niezaakceptowaną próbę z commita `3d10d54`: `RunState` jest w niej `MonoBehaviour`, zależy od `UnityEngine` i został częściowo podłączony do komponentów legacy. Próba jest zastanym materiałem migracyjnym, nie dowodem realizacji tej karty, i musi zostać oceniona od początku względem Rationale oraz kryteriów akceptacji.

**Oczekiwany rezultat:** Czysty C# `RunState` posiada zasoby, bieżący etap, seed, wyposażenie i wynik wyprawy; można go utworzyć, zmienić i zresetować bez sceny.

**Zakres:** Nowa assembly domenowa, wartości i inwarianty `RunState`, jawne metody mutacji oraz testy. Pola przyszłych systemów mogą mieć stabilne typy/placeholdery, ale bez ich mechanik.

**Non-goals:** Bez JSON-a, atlasu, generatora, pełnego snapshotu planszy, UI lub przepisywania wszystkich komponentów.

**Zależności:** `M1.1` i zielona bramka M0.

**Dozwolony obszar plików:** `/Assets/Scripts/Core/State/**`, odpowiedni asmdef, `/Assets/Tests/EditMode/**` i `.meta`.

**Kryteria akceptacji:** Nowy run ma poprawne wartości początkowe z konfiguracji; mutacje respektują inwarianty; `Dead`/`Won` są jawne; dwa runy nie współdzielą kolekcji; kod domenowy nie zależy od `UnityEngine`.

**Plan testów:** EditMode dla tworzenia, mutacji, granic, resetu, kopiowania kolekcji i końca runu; pełny dotychczasowy zestaw regresji.

**Wpływ na save i kompatybilność:** Brak trwałego zapisu w tym tickecie. Struktura staje się źródłem przyszłego DTO, ale nie jest nim bezpośrednio.

**Wymagany handoff:** Opisać inwarianty i uzasadnić każde pole. Wskazać, jak potraktowano próbę z `3d10d54` oraz które obecne komponenty nadal przechowują kopie do czasu `M1.4`.

**Wynik wykonania 2026-09-01:** Dodano niezależną od Unity assembly `HallowBlaze.Core.State` z `noEngineReferences = true`. `RunState` posiada caller-supplied `RunId` i deterministyczny `RunSeed` jako tożsamość wyprawy, `CurrentDay` i stabilny tekstowy `WorldNodeId` jako postęp, `Health` i `Food` jako nieujemne zasoby, dokładnie dwa niezmienne placeholdery `ToolSlotState`, historię trasy tylko do odczytu oraz jawny status `Active` / `Dead` / `Won`. Jedna walidowana `RunStateConfiguration` dostarcza wszystkie wartości początkowe. Puste ID i ID z brzegowymi białymi znakami są odrzucane; zużycie zasobów clampuje do zera bez automatycznego wyboru wyniku, wzrost używa kontrolowanego overflow, a terminalny run odrzuca dalsze mutacje. Reset przyjmuje nową tożsamość i seed, odtwarza konfigurację, czyści trasę oraz oba sloty i ponownie ustawia `Active`.

Próbę `3d10d54` oceniono jako legacy `MonoBehaviour` zależny od `UnityEngine`; nie została przyjęta jako domenowy model ani zmieniona w tej karcie. `Assets/Scripts/RunState.cs`, `GameManager` i `PlayerScript` pozostają tymczasowymi kopiami/integracją legacy do migracji w `M1.4`. Nie dodano DTO, JSON-a, UI, profilu ani mechaniki używania narzędzi.

**Wynik walidacji:** Filtrowane `RunStateTests` przeszły `16/16`, pełne EditMode `17/17`, a pełne PlayMode `15/15`; wszystkie przebiegi Unity `6000.3.21f1` zakończyły się kodem `0`. `git diff --check`, diagnostyka edytora, komplet wymaganych `.meta`, zamknięta allowlista oraz brak zmian w legacy i `ProjectSettings` przeszły końcowy gate. Pierwszy niezależny review wykrył akceptowanie ID z brzegowym whitespace i zakończył się `Fail`; po dodaniu walidacji i testów regresji ponowny `qwen-reviewer` nie znalazł materialnych problemów i wydał `Pass`.

---

## `M1.3` — Autorytatywny `ProfileState`

**Status:** `Done` — writer: `qwen-developer`; review 2026-09-03: `Pass`
**Ukończono:** 2026-09-03 — ProfileStateTests `15/15`, pełne EditMode `32/32`, pełne PlayMode `15/15`, integrity gate `PASS_WITH_AUTHORIZED_EXCEPTIONS`.
**Priorytet:** P0  
**Powiązany kontrakt:** sekcje 4, 5, 6.1–6.3 i 21.3.

**Rationale:** Atlas i wiedza mają przetrwać śmierć, lecz nie mogą wyciekać do stanu pojedynczego runu. Osobny profil jest technicznym odpowiednikiem obietnicy „wiedza gracza jest progresją”.

**Obecne zachowanie:** Trwałość ogranicza się głównie do wyników/`PlayerPrefs`; nie istnieje model profilu ani rozróżnienie odkryć od bieżącej trasy.

**Oczekiwany rezultat:** Czysty `ProfileState` przechowuje stabilne ID odkrytych miejsc, dróg i faktów oraz statystyki potrzebne wyłącznie profilowi.

**Zakres:** Typy profilu, monotoniczne operacje odkrywania, deduplikacja i testy niezależności od `RunState`.

**Non-goals:** Bez UI atlasu, zapisu plikowego, procentu ukończenia, bonusów statystyk, odkrywania ukrytej topologii ani rozstrzygnięcia fabularnego O-001.

**Zależności:** `M1.2`.

**Dozwolony obszar plików:** `/Assets/Scripts/Core/State/**`, `/Assets/Tests/EditMode/**` i `.meta`.

**Kryteria akceptacji:** Ponowne odkrycie jest idempotentne; nowy run nie czyści profilu; nowy profil jest pusty; kolekcje nie są publicznie modyfikowalne; brak zależności od Unity.

**Plan testów:** EditMode dla wszystkich przejść discovery, duplikatów, serializowalnych stabilnych ID i izolacji dwóch profili/runów.

**Wpływ na save i kompatybilność:** Definiuje przyszłe dane trwałe, ale jeszcze ich nie zapisuje. Nie importuje automatycznie obecnych rekordów.

**Wymagany handoff:** Macierz „żyje w Profile / Run / późniejszym BoardState” oraz lista świadomie pominiętych danych.

**Wynik wykonania 2026-09-03:** Dodano czysty `ProfileState` z niezmienną tożsamością profilu i wersją świata, uporządkowanymi widokami tylko do odczytu dla trwałych ID oraz idempotentnymi operacjami discovery. `ProfileRunSummary` przyjmuje terminalne `Dead`/`Won`; duplikaty są idempotentne, konflikty kontrolowane, a agregaty runów i dni aktualizowane transakcyjnie z kontrolą overflow. Kod nie zależy od Unity.

**Macierz własności:** profil posiada tożsamość świata, trwałą wiedzę, terminalne summaries i agregaty; run posiada seed, dzień, bieżący węzeł, zasoby, trasę, wynik i narzędzia; przyszły BoardState posiada siatkę, aktorów, przedmioty i efekty pola.

**Świadomie pominięto:** stopnie discovery M2.3, pełne summary M8.7, persistence, UI, session i BoardState. Profil nie zawiera health, food, weather ani tools.

**Walidacja:** Unity 6000.3.21f1: `15/15`, `32/32`, `15/15`, wszystkie kody `0`; build, diagnostyka, `git diff --check`, `.meta` i integrity gate przeszły. Właściciel zaakceptował usunięcie nieużywanego `SENTIS_ANALYTICS_ENABLED`. Niezależny `qwen-reviewer`: `Pass`.

---

## `M1.4` — `GameSession` i migracja własności stanu

**Status:** `Done` — writer: `GitHub Copilot`; review 2026-09-04: `Pass`
**Ukończono:** 2026-09-04 — `GameSessionTests` `10/10`, pełne EditMode `42/42`, pełne PlayMode `21/21`, integrity gate `PASS`.
**Priorytet:** P0  
**Powiązany kontrakt:** sekcje 6, 21.2 i 21.5.

**Rationale:** Same klasy stanu nie usuną błędu, jeśli `GameManager` i `PlayerScript` nadal są równoległymi właścicielami. Sesja ma zapewnić jedno miejsce składania profilu i runu, a widoki mają wyłącznie obserwować lub wysyłać intencje.

**Obecne zachowanie:** `GameManager` łączy stan, tury, sceny, UI i listę przeciwników; `PlayerScript.OnDisable` kopiuje dane.

**Oczekiwany rezultat:** `GameSession` posiada dokładnie jeden `ProfileState` i opcjonalny `RunState`; `GameManager` jest przejściową fasadą/composition root, a gracz nie zapisuje stanu przy wyłączeniu.

**Zakres:** Wprowadzić sesję, przepiąć zdrowie/jedzenie/dzień na pojedyncze źródło, dodać zdarzenia/odczyt dla UI i usunąć kopiowanie w cyklu życia.

**Non-goals:** Bez docelowego resolvera tur, atlas UI, JSON-a, nowego menu czy zmiany balansu.

**Zależności:** `M1.2` i `M1.3`.

**Dozwolony obszar plików:** `/Assets/Scripts/Core/Session/**`, `GameManager.cs`, `PlayerScript.cs`, bezpośrednie adaptery UI, testy i jawnie wymagane prefaby/sceny dopiero po zatwierdzeniu przez Coordinatora.

**Kryteria akceptacji:** Zmiana sceny zachowuje ten sam run; wyłączenie prefabu nie zmienia zasobów; UI pokazuje dane sesji; nowy run tworzy nową instancję; brak dwóch zapisywalnych kopii health/food/day.

**Plan testów:** EditMode sesji; PlayMode z przeładowaniem sceny i odtworzeniem prefabu; ręczny menu → poziom → następny poziom → game over.

**Wpływ na save i kompatybilność:** Obecne `PlayerPrefs` nie są jeszcze migrowane; w handoffie należy jawnie opisać tymczasowe zachowanie rekordów.

**Wymagany handoff:** Diagram własności przed/po, lista usuniętych kopii oraz dowód przejścia cyklu sceny.

**Wynik wykonania 2026-09-04:** Dodano niezależną od Unity assembly `HallowBlaze.Core.Session`. `GameSession` posiada jeden `ProfileState` i opcjonalny domenowy `RunState`, zapewnia jawne lifecycle i typowane eventy oraz odrzuca mutacje bez aktywnego runu. `GameManager` stał się composition root utrzymującym sesję między scenami, a `PlayerScript` adapterem bez zapisywalnych kopii health, food lub dnia. Usunięto legacy `RunState : MonoBehaviour`. Przejście `Main → Main` zachowuje run i zwiększa dzień raz; produkcyjny game over terminalizuje run, a restart przez przycisk tworzy świeży run `100/100/day 1` przy tej samej sesji i profilu. Gathering przestrzega walidacji, nagrody przed kosztem i jednej tury. `HighScore` świadomie pozostaje w `PlayerPrefs`; save/`Continue` i pełny resolver tur nie weszły do zakresu.

**Wynik walidacji:** Unity `6000.3.21f1`: filtrowane `GameSessionTests` `10/10`, `PlayModeInfrastructureTests` `6/6`, `GameSessionLifecycleTests` `4/4`, pełne EditMode `42/42` i pełne PlayMode `21/21`; wszystkie końcowe przebiegi miały kod `0`, bez failed/skipped. Diagnostyka, logi Unity, `git diff --check`, legacy GUID, chroniony `.meta` i porównanie ze snapshotami przeszły końcowy gate. Niezależny `qwen-reviewer` nie znalazł materialnych problemów i wydał `Pass`. Pełny raport: [`Validation/M1.4.md`](Validation/M1.4.md).

---

## `M1.5` — Wersjonowane DTO i mapowanie stanu

**Status:** `Done` — writer: `GitHub Copilot`; review 2026-09-05: `Pass`
**Ukończono:** 2026-09-05 — `PersistenceDtoTests` `18/18`, pełne EditMode `60/60`, integrity gate `PASS`.
**Priorytet:** P0  
**Powiązany kontrakt:** sekcje 6.3 i 21.3–21.4.

**Rationale:** Atlas będzie najcenniejszym artefaktem gracza, a serializowanie bezpośrednio klas domenowych związałoby rozwój reguł z formatem pliku. Osobne DTO i mapowanie tworzą kontrolowaną granicę wersjonowania przed dodaniem operacji dyskowych.

**Obecne zachowanie:** Brak jawnych DTO profilu/runu, wersjonowania i mapowania; bieżące modele są obiektami runtime.

**Oczekiwany rezultat:** Osobne DTO profilu i runu mają `schemaVersion`, jawne mapowanie do/z domeny oraz walidację wymaganych pól. Round-trip nie traci informacji.

**Zakres:** DTO schema v1, mappery, walidacja danych i serializacja/deserializacja do tekstu przez istniejące możliwości platformy. Test używa pamięci lub katalogu tymczasowego, ale nie implementuje jeszcze produkcyjnego filesystem store.

**Non-goals:** Bez produkcyjnego zapisu plikowego, atomowej zamiany, backupu, chmury, szyfrowania, leaderboardu, pełnego mid-board snapshotu lub importu dowolnych starych wersji prototypu.

**Zależności:** `M1.4`.

**Dozwolony obszar plików:** `/Assets/Scripts/Core/Persistence/Dto/**`, `/Mapping/**`, testy; `Packages` i sceny zabronione.

**Kryteria akceptacji:** Round-trip zachowuje profil i run; brak/duplikat wymaganych ID daje kontrolowany błąd; nieznana przyszła wersja nie jest interpretowana jako v1; DTO nie zawiera Unity object references; log nie wypisuje pełnych danych profilu.

**Plan testów:** EditMode dla round-trip, minimalnych/maksymalnych danych, błędnych ID, brakujących pól i przyszłej wersji. Testy serializacji nie dotykają realnego profilu użytkownika.

**Wpływ na save i kompatybilność:** Powstaje logiczna schema v1. Prototypowe `PlayerPrefs` pozostają nietknięte, chyba że Coordinator zatwierdzi osobną prostą migrację.

**Wymagany handoff:** Przykład zredagowanego DTO, tabela pole domeny ↔ pole DTO i błędów walidacji.

**Wynik wykonania 2026-09-05:** Dodano niezależną od `UnityEngine` assembly `HallowBlaze.Core.Persistence` z osobnymi DTO schema v1 dla profilu i runu, jawnymi mapperami oraz tekstowym serializerem Json.NET. Mappery odtwarzają pełny `ProfileState` i `RunState`, zachowując kolejność kolekcji, oba sloty narzędzi i status terminalny. Walidacja odbywa się przed utworzeniem obserwowalnego stanu, odrzuca brakujące pola, niepoprawne i zduplikowane stabilne ID, wadliwe wartości, duplikaty właściwości JSON oraz każdą wersję inną niż v1. Komunikaty błędów nie zawierają danych profilu. Nie dodano store'a, I/O, backupu, migracji `PlayerPrefs`, `Continue` ani snapshotu planszy.

**Wynik walidacji:** Unity `6000.3.21f1`: filtrowane `PersistenceDtoTests` `18/18` i pełne EditMode `60/60`; oba końcowe przebiegi miały kod `0`, bez failed/skipped/inconclusive. Diagnostyka, `git diff --check`, komplet `.meta`, zamknięta allowlista i porównanie ze snapshotami przeszły. Pierwszy review wykrył akceptowanie `null` jako pustego `toolId`; po naprawie i teście regresji ponowny niezależny `qwen-reviewer` wydał `Pass`. Pełny raport: [`Validation/M1.5.md`](Validation/M1.5.md).

---

## `M1.6` — Atomowy file store, backup i recovery

**Status:** `Done`
**Priorytet:** P0
**Powiązany kontrakt:** sekcje 6.3 i 21.4.

**Rationale:** Poprawny format nie wystarcza, jeśli przerwany zapis może skasować atlas. Oddzielny ticket filesystemu pozwala wstrzykiwać awarie i reviewować operacje I/O bez równoczesnej zmiany lifecycle gry.

**Obecne zachowanie:** DTO v1 działa w pamięci/testach, lecz gra nie ma produkcyjnego repozytorium, backupu ani recovery.

**Oczekiwany rezultat:** Osobne repozytoria profilu i runu zapisują pod `persistentDataPath` przez plik tymczasowy, kontrolowaną zamianę oraz ostatni poprawny backup; load ma typowane wyniki.

**Zakres:** `ISaveStore`, adapter ścieżki Unity, implementacja filesystemu, flush/replace właściwe dla platformy referencyjnej, backup, recovery i migracja testowa v0→v1.

**Non-goals:** Bez menu/lifecycle, chmury, background sync, szyfrowania, mid-board snapshotu i pisania do prawdziwych danych użytkownika w testach.

**Zależności:** `M1.5` i rozstrzygnięta O-004 dla gwarancji platformowych filesystemu.

**Dozwolony obszar plików:** `/Assets/Scripts/Core/Persistence/Storage/**`, adapter Unity persistence path, tests i dokumentacja formatu; `Packages` zabronione.

**Kryteria akceptacji:** Przerwany zapis nie niszczy ostatniej poprawnej wersji; uszkodzony aktywny plik próbuje backupu; profil i run są osobnymi plikami; brak pliku jest normalnym typowanym wynikiem; przyszła schema nie jest nadpisywana.

**Plan testów:** EditMode na unikalnym katalogu tymczasowym dla success, missing, corrupt, interrupted replace, backup, permissions/error i migration; PlayMode ścieżki `persistentDataPath` z nazwą testową, nigdy realnym profilem.

**Wpływ na save i kompatybilność:** Materializuje schema v1 na dysku. Każda migracja działa na kopii/backupie i jest testowana przed zastąpieniem aktywnego pliku.

**Wymagany handoff:** Diagram plik temp/current/backup, tabela błędów/reakcji, lokalizacje testowe i potwierdzenie cleanupu wyłącznie własnego katalogu tymczasowego.

**Wynik wykonania 2026-09-08:** Dodano niezależny od Unity filesystem store dla osobnych plików profilu i runu. Zapis używa unikalnego pliku tymczasowego w katalogu docelowym, trwałego flushu oraz `File.Replace` z ostatnią poprawną kopią na referencyjnym PC. Load zwraca typowane wyniki dla braku, uszkodzenia, recovery, przyszłej schemy i błędów I/O. Minimalna migracja v0→v1 zmienia wyłącznie jawną wersję dokumentu, waliduje pełne v1 przed zastąpieniem i zachowuje źródło jako backup. Adapter Unity izoluje testowe katalogi pod `persistentDataPath/tests`.

**Wynik walidacji:** Unity `6000.3.21f1`: filtrowane `PersistenceStorageTests` `9/9`, pełne EditMode `69/69` i filtrowane PlayMode `PersistencePathTests` `1/1`; wszystkie przebiegi zakończone kodem `0`, bez failed/skipped/inconclusive. Pełny raport: [`Validation/M1.6.md`](Validation/M1.6.md).

## `M1.7` — Cykl `New Run`, `Continue`, `Dead`, `Won`

**Status:** `Done`  
**Priorytet:** P0  
**Powiązany kontrakt:** sekcje 6.2, 6.6, 19 oraz O-001 i O-006.

**Rationale:** Oddzielne modele i zapis muszą zostać spięte jawną maszyną stanów. Inaczej śmierć może skasować profil albo `Continue` wznowić nieprawidłowy moment.

**Obecne zachowanie:** Gra posiada głównie game over i rosnący licznik dni; nie ma jawnego zwycięstwa ani rozróżnionych operacji sesji.

**Oczekiwany rezultat:** Sesja obsługuje tworzenie runu, wznowienie między planszami, zakończenie `Dead`/`Won` oraz powrót do profilu bez utraty odkryć.

**Zakres:** Jawne przejścia lifecycle, autosave na granicach plansz, bezpieczne menu actions, zachowanie `Exit to Menu` zgodne z rozstrzygniętą O-006 oraz komunikaty dla braku/uszkodzonego run save.

**Non-goals:** Bez pełnego finału fabularnego, mid-board save, atlasowej grafiki i ostatecznej narracji tożsamości postaci.

**Zależności:** `M1.6` i zaakceptowana decyzja O-006 wpisana do `GameDesignContract.md`; O-001 może pozostać nierozstrzygnięte tylko na poziomie tekstu, nie semantyki wspólnego profilu.

**Dozwolony obszar plików:** Sesja/persistence, adapter scen/menu, jawnie wskazane sceny/prefaby UI i testy.

**Kryteria akceptacji:** `Continue` istnieje tylko dla aktywnego poprawnego runu; `ActiveSavedRun + ExitToMenu` zachowuje albo zamyka run save dokładnie według zaakceptowanej O-006, nigdy nie usuwa profilu i pozostawia widoczność `Continue` spójną z wynikiem; death/win zamykają run save po zapisaniu profilu; crash pomiędzy planszami wraca do ostatniej zatwierdzonej granicy; nowy run nie czyści profilu.

**Plan testów:** EditMode tabela wszystkich dozwolonych/zabronionych przejść, w tym `ActiveSavedRun + ExitToMenu` według O-006; PlayMode powrót do menu i restart aplikacji na każdej granicy; ręczne testy przycisków, widoczności `Continue` i błędnego save.

**Wpływ na save i kompatybilność:** Używa schema v1; semantyka zachowania lub zamknięcia run save wynika wyłącznie z zaakceptowanej O-006, a każda zmiana musi przejść przez repozytorium i backup.

**Wymagany handoff:** Odniesienie do rozstrzygniętej O-006, tabela stanów/przejść wraz z `ActiveSavedRun + ExitToMenu` oraz lista dokładnych momentów autosave.

**Wynik wykonania 2026-09-09:** O-006 rozstrzygnięto na zachowanie poprawnego run save po `Exit to Menu`. Dodano domenowy koordynator lifecycle dla `New Run`, `Continue`, checkpointów planszy, `Dead`, `Won` i jawnego porzucenia. Menu pokazuje osobny `Continue`, aktywny wyłącznie dla poprawnego aktywnego save. Terminalny wynik zapisuje podsumowanie profilu, usuwa oba pliki runu i może bezpiecznie ponowić persistence po błędzie bez duplikowania podsumowania.

**Wynik walidacji:** Unity `6000.3.21f1`: końcowe pełne EditMode `78/78`, pełne PlayMode `23/23`, inspekcja scen `Menu` i `Main` przez Unity CLI bez Missing Script oraz poprawny callback `ContinueByName`; failed/skipped/inconclusive `0`. Niezależny review doprowadził do ujednolicenia walidacji `Continue` dla UI i wykonania. Pełny raport: [`Validation/M1.7.md`](Validation/M1.7.md).

---

## `M1.8` — Test kontraktu własności i trwałości

**Status:** `Done`
**Priorytet:** P0
**Powiązany kontrakt:** sekcje 6, 19 i 22.

**Rationale:** M1 jest refaktorem ryzykownym, bo błędy ujawniają się dopiero po zmianie sceny, śmierci lub restarcie procesu. Jedna macierz integracyjna chroni przed regresją w kolejnych etapach.

**Obecne zachowanie:** Poszczególne testy ticketów nie tworzą jeszcze pełnego dowodu, że profil i run zachowują się odmiennie przez cały lifecycle.

**Oczekiwany rezultat:** Automatyczna macierz potwierdza własność danych, granice zapisu i izolację kolejnych runów.

**Zakres:** Testy scenariuszy: nowy profil, nowy run, pauza i wznowienie, porzucenie legacy runu, `Exit to Menu` dla docelowego runu zgodne z rozstrzygniętą O-006, przejście planszy, restart, death, kolejny run, win, uszkodzony save i dwa profile w izolacji.

**Non-goals:** Bez nowego gameplayu, balansu, UI atlasu lub optymalizacji.

**Zależności:** `M1.1`–`M1.7`.

**Dozwolony obszar plików:** `/Assets/Tests/**`, fixtures/fakes persistence i `/Docs/Validation/M1.8.md`.

**Kryteria akceptacji:** Wszystkie przejścia z kontraktu mają test pozytywny i istotne przejścia zabronione test negatywny; testy nie dotykają prawdziwych save'ów; kolejność uruchomienia nie wpływa na wynik.

**Plan testów:** Pełne EditMode i PlayMode uruchomione dwukrotnie w innej kolejności; ręczny smoke na kopii testowego profilu.

**Wpływ na save i kompatybilność:** Nie zmienia schematu; fixtures muszą jawnie podawać wersję.

**Wymagany handoff:** Macierz scenariusz → test → wynik oraz wszystkie niepokryte zachowania.

**Wynik wykonania 2026-09-10:** Rozszerzono macierz o strukturalne potwierdzenie schema v1, odrzucenie `Continue` przy uszkodzonym profilu bez mutowania poprawnych plików runu oraz PlayMode dla odtworzenia zatwierdzonej granicy przez świeży `GameManager`, `GameOver` i `WinGame`. Wszystkie testy używają izolowanych katalogów tymczasowych. Właściciel zaakceptował ręczny smoke: ruch kafelkowy i kontakt z zombie działały poprawnie, a `Continue` zachował właściwy dzień. Brak odtworzenia układu planszy pozostaje osobnym zakresem M1.10; powrót z ekranu porażki pozostaje osobnym M1.11.

**Wynik walidacji:** Unity `6000.3.21f1`: Pass 1 EditMode → PlayMode `85/85` i `26/26`; Pass 2 PlayMode → EditMode `26/26` i `85/85`; failed/skipped/inconclusive `0`. Niezależny review nie wykazał materialnych błędów automatycznej macierzy. Pełny raport: [`Validation/M1.8.md`](Validation/M1.8.md).

## `M1.9` — Regresja ruchu kafelkowego i kontaktu z zombie

**Status:** `Done` — poprawka, niezależny review i ponowny manualny smoke 2026-09-12: `Pass`
**Priorytet:** P0
**Powiązany kontrakt:** sekcje 6.4, 9.2, 9.3 i 22.

**Rationale:** Ręczny smoke M1.8 ujawnił regresję podstawowej pętli gry: postać nie przesuwa się stabilnie o dokładnie jedno pole na zaakceptowane wejście, a kontakt z zombie rzadko wywołuje oczekiwaną interakcję. Dalsza walidacja lifecycle nie jest wiarygodna, jeśli ruch, koszt tury i kolizja zależą od chwilowego położenia colliderów lub trwającej coroutine.

**Obecne zachowanie:** `PlayerScript` i `MovingObject` nadal używają `Transform`/`Rigidbody2D`, `Physics2D.Linecast`, colliderów i coroutine jako bieżącego rozstrzygnięcia ruchu. W smoke postać poruszała się nieregularnie, a atak przy spotkaniu z zombie był trudny do wywołania. Wcześniejszy M0.8 potwierdził pojedynczą próbę wejścia, ale nie chroni obecnej geometrii ruchu i kontaktu po zmianach M1.

**Oczekiwany rezultat:** Jedno zaakceptowane wejście przesuwa gracza z centrum jednego pola do centrum dokładnie jednego sąsiedniego pola i nalicza dokładnie jeden koszt. Przytrzymany kierunek wykonuje kolejne kroki, gdy sterowanie wraca do gracza. Zombie zachowują obecny rytm jednej faktycznej akcji na dwa ruchy gracza. Odrzucone wejście nie przesuwa i nie kosztuje. Kontakt gracza i zombie jest rozstrzygany niezawodnie dla właściwego pola, bez wymagania przypadkowego nakładania colliderów.

**Zakres:** Odtworzyć regresję testem, usunąć zależność tempa interpolacji od relacji klatek renderu do kroków fizyki oraz ustabilizować wykrywanie interakcji gracz–zombie. Zachować przytrzymane wejście, obecną turowość, rytm zombie i delegację kosztów do `RunState`; bez nowej synchronizacji ruchu.

**Non-goals:** Bez pełnego resolvera M3, nowego Input Systemu, pathfindingu, nowych typów przeciwników, balansu obrażeń, przebudowy generatora i zmian save schema.

**Zależności:** `M1.7`; ewentualne ponowne otwarcie wymaga deterministycznej reprodukcji.

**Dozwolony obszar plików:** `PlayerScript`, `MovingObject`, `Enemy`, niezbędne adaptery tury oraz skupione testy EditMode/PlayMode. Sceny i prefaby tylko wtedy, gdy test wykaże błędną konfigurację istniejących colliderów lub Rigidbody2D.

**Kryteria akceptacji:** Test przed poprawką odtwarza nieregularny lub wielopolowy ruch albo zawodny kontakt; po poprawce seria wejść kończy się zawsze na całkowitych współrzędnych siatki; jedno rozstrzygnięcie daje najwyżej jeden ruch i jeden koszt; przytrzymany kierunek może wykonać kolejny ruch po odzyskaniu tury; zombie wykonuje jedną faktyczną akcję na dwa ruchy gracza; zwykła przeszkoda pozostaje darmowa, a ściana zużywa jedną turę; kontakt z zombie wywołuje dokładnie jeden właściwy skutek; przejście przez wyjście nadal działa.

**Plan testów:** Skupione PlayMode bez stałego oczekiwania jako jedynej asercji: szybkie naprzemienne wejścia, przytrzymanie klawisza, ruch po czterech kierunkach, blokada, ściana, wyjście i kontakt z zombie z obu osi. Następnie pełne EditMode/PlayMode oraz ręczny smoke na co najmniej dwóch wygenerowanych planszach z kontrolą pozycji, food, numeru dnia i rytmu zombie.

**Wpływ na save i kompatybilność:** Bez zmiany schematu. Naprawa nie może zapisywać pozycji scenowego `Transform` jako stanu domenowego.

**Wymagany handoff:** Minimalna reprodukcja przed poprawką, opis przyczyny źródłowej, tabela wejście → ruch → koszt → faza zombie oraz wynik manualnego kontaktu z zombie.

**Wynik wykonania 2026-09-12:** Po wycofaniu nieudanej blokady ruchu i latcha wejścia czerwony PlayMode potwierdził, że `Rigidbody2D.MovePosition` użyte w coroutine renderowej pozostawiało gracza na `x = 0.057` po sekundzie ruchu o skonfigurowanym czasie `0.2 s`. `MovingObject` aktualizuje teraz bezpośrednio pozycję kinematycznego body w istniejącej coroutine. Nie dodano stanu ruchu ani synchronizacji tur; `PlayerScript.Update()` i `Enemy.skipMove` pozostają zgodne z bazą M1.10. `LevelImage` jest przenoszony pod HUD Food/Health. Bez zmiany schematu save. Pełny raport: [`Validation/M1.9.md`](Validation/M1.9.md).

**Wynik walidacji:** Unity `6000.3.21f1`: końcowe PlayMode `32/32`, EditMode `88/88`; failed/skipped/inconclusive `0`. Skupione testy potwierdziły czas ruchu, rozłączne pola gracza i zombie, rytm dwóch ruchów gracza na jedną akcję zombie oraz HUD realnej sceny. Niezależny review i ponowny ręczny smoke: `Pass`.

## `M1.10` — Stabilna plansza po `Continue`

**Status:** `Done` — writer: `codex-lead` po dwóch błędach `502` lokalnego writera; review 2026-09-11: `Pass`
**Priorytet:** P0
**Powiązany kontrakt:** sekcje 6.5, 7, 16 i 19.

**Rationale:** Ręczny smoke M1.8 wykazał, że `Continue` zachowuje dzień i zasoby runu, lecz ponowne załadowanie sceny generuje inny układ planszy i ustawia gracza w pozycji startowej. Pozwala to bez kosztu wielokrotnie wracać do menu i losować korzystniejszą sytuację, więc zapis granicy planszy nie odtwarza faktycznie zatwierdzonego stanu.

**Obecne zachowanie:** M1.7 zapisuje `RunState` na granicy planszy, ale nie zapisuje pełnego snapshotu środka planszy. `BoardManager` generuje układ przy wejściu do sceny z losowości niezwiązanej wystarczająco z trwałym identyfikatorem bieżącej planszy. Sam `runSeed` nie gwarantuje obecnie identycznego układu po `Continue`.

**Oczekiwany rezultat:** `Exit to Menu` i restart aplikacji na zatwierdzonej granicy wczytują ten sam układ planszy oraz tę samą pozycję startową dla danego runu i etapu. Powtarzanie `Continue` nie rerolluje przeszkód, zasobów ani zombie. Mid-board resume pozostaje poza zakresem: niezapisane akcje wracają do początku tej samej zatwierdzonej planszy.

**Zakres:** Wprowadzić stabilną tożsamość/seeda lokalnej planszy wyprowadzoną z trwałych danych runu i etapu albo zapisać minimalny deterministyczny opis potrzebny do rekonstrukcji. Rozdzielić RNG gameplayowe od kosmetycznego i dopiąć rekonstrukcję w ścieżce `Continue`.

**Non-goals:** Bez pełnego `BoardState` snapshotu środka planszy, wyboru trasy M2, nowego generatora model-first, solvera, balansu i zmian kosmetycznych.

**Zależności:** `M1.7`; rozwiązanie ma pozostać kompatybilne z planowanymi `M2.1`–`M2.6` i nie zastępować ich.

**Dozwolony obszar plików:** Minimalny stan runu/persistence potrzebny dla identyfikacji planszy, `BoardManager` i adapter uruchomienia sceny, migracja save v1 jeśli konieczna oraz testy i `/Docs/Validation/M1.10.md`.

**Kryteria akceptacji:** Dwa kolejne `Continue` tego samego zapisu dają identyczny hash gameplayowego układu i tę samą pozycję startową; inny run lub zatwierdzony następny etap może dać inny układ; dodatkowy dźwięk/animacja nie zmienia planszy; powrót po niezapisanej akcji nie zachowuje tej akcji, ale nie rerolluje planszy; istniejące save'y mają jawną migrację lub zaakceptowaną obsługę braku nowego pola.

**Plan testów:** EditMode deterministycznego wyprowadzenia seeda i round-trip/migracji; PlayMode New Run → hash planszy → Exit to Menu → Continue → ten sam hash, wykonane wielokrotnie i po restarcie procesu. Negatywny test oddzielnego runu oraz ręczna próba wielokrotnego `Continue` bez możliwości rerollu.

**Wpływ na save i kompatybilność:** Potencjalne rozszerzenie wersjonowanego DTO runu. Nie wolno uzależniać od `UnityEngine.Random.state`, kolejności `Instantiate`, czasu ani `InstanceID`.

**Wymagany handoff:** Definicja tożsamości planszy, reguła seeda, wynik hashy przed/po restartach oraz decyzja migracyjna dla istniejącego save v1.

**Wynik wykonania 2026-09-11:** Tożsamość planszy jest wyprowadzana deterministycznie z wersjonowanej domeny `hallowblaze.board-layout.v1`, `RunId`, `RunSeed`, `CurrentDay` i `WorldNodeId`. Nowe `RunId` używa utrwalanego GUID zamiast zegara. Gameplayowy `System.Random` steruje pozycjami, liczbą i typem obiektów oraz dropem jedzenia; `UnityEngine.Random` pozostał wyłącznie w warstwie kosmetycznej. `Exit to Menu` zachowuje ostatni checkpoint i nie utrwala mutacji środka planszy. Schema v1 nie wymaga zmiany, ponieważ wszystkie składniki tożsamości były już zapisane.

**Wynik walidacji:** Po korekcie review końcowa sekwencja w świeżych procesach Unity `6000.3.21f1`: PlayMode `26/26`, następnie EditMode `88/88`; failed/skipped/inconclusive `0`. Dwa kolejne `Continue` odtworzyły hash `7BFA4514C1D91EF0D9D3AD92A898CE523C0CF15AD424D45F9B07D72FF5CCFA2F` oraz pozycję startową `(0, 0, 0)`. Niezależny re-review zakończył się `Pass`; ręczny smoke pozostaje jawnie `Not run`. Pełny raport: [`Validation/M1.10.md`](Validation/M1.10.md).

## `M1.11` — Powrót do menu z ekranu porażki

**Status:** `Done` — writer: `GitHub Copilot`; review 2026-09-12: `Pass`
**Ukończono:** 2026-09-12 — pełne EditMode `83/83`, pełne PlayMode `27/27`, ręczny smoke przycisku `Menu` `Passed`.
**Priorytet:** P1
**Powiązany kontrakt:** sekcje 6.5, 6.6 i 19.

**Rationale:** Ekran porażki udostępnia obecnie tylko natychmiastowy restart. W ręcznym smoke M1.8 wymuszało to rozpoczęcie kolejnego runu i uniemożliwiało naturalne sprawdzenie, że zakończony run nie oferuje `Continue` w menu głównym.

**Obecne zachowanie:** Po `GameOver` aktywowany jest `RestartBttn`, który wywołuje `RestartGame`. Brakuje jawnej akcji powrotu do menu z terminalnego stanu.

**Oczekiwany rezultat:** Widok porażki oferuje rozłączne akcje `Restart` i `Menu`. `Menu` wraca do menu głównego bez tworzenia nowego runu; zakończony run pozostaje zamknięty, profil i jego podsumowanie są zachowane, a `Continue` nie jest dostępne dla zakończonego runu.

**Zakres:** Dodać akcję i kontrolkę `Menu` do istniejącego widoku game over, wykorzystać obecną ścieżkę terminalizacji i bezpiecznie załadować scenę menu. Ujednolicić blokadę wielokrotnego kliknięcia z restartem.

**Non-goals:** Bez nowego ekranu podsumowania, UI atlasu, leaderboardu sieciowego, zmiany warunków death/win i redesignu menu głównego.

**Zależności:** `M1.7`; pozostaje wymagane do domknięcia bramki całego M1.

**Dozwolony obszar plików:** `GameManager`, istniejący ekran game over i jego skrypty/przyciski, konieczna scena/prefab oraz skupione testy PlayMode i `/Docs/Validation/M1.11.md`.

**Kryteria akceptacji:** Po death przyciski `Restart` i `Menu` są widoczne i działają dokładnie raz; `Menu` nie tworzy runu ani nie usuwa profilu; po wejściu do menu `Continue` jest niedostępne dla zakończonego runu; `Restart` nadal tworzy świeży run; czas i input nie pozostają zablokowane; scena nie ma brakujących referencji ani `Missing Script`.

**Plan testów:** PlayMode death → Menu → brak `Continue` → zachowany profil oraz death → Restart → świeży run. Ręczny smoke obu przycisków, wielokrotnego kliknięcia i powrotu do menu.

**Wpływ na save i kompatybilność:** Bez zmiany schematu. Akcja `Menu` korzysta z już zakończonego lifecycle i nie może ponownie dopisywać podsumowania.

**Wymagany handoff:** Zrzut struktury widoku game over, tabela obu akcji i stanów persistence oraz wynik ręcznego smoke’a.

**Wynik wykonania 2026-09-12:** Widok game over udostępnia osobne przyciski `Restart` i `Menu` z jedną bramką dokładnie-raz. `Menu` jest dostępne wyłącznie po pełnym sukcesie terminalizacji, wraca do sceny menu bez tworzenia runu i zachowuje profil z pojedynczym podsumowaniem `Dead`; `Continue` pozostaje wtedy nieinteraktywne. `Restart` nadal tworzy jeden świeży run. Obie akcje przywracają czas i input, a `GameManager` zachowuje subskrypcję zmian scen. Schema save pozostała bez zmian.

**Wynik walidacji:** Unity `6000.3.21f1`: końcowe pełne PlayMode `27/27`, pełne EditMode `83/83` oraz skupione przypadki Menu i błędu terminalizacji `2/2`; failed/skipped/inconclusive `0`. Rzeczywisty test scenowy wykonał serializowane callbacki `Restart` i `ReturnToMenu`, potwierdził brak `Missing Script`, zachowany `profile.json`, usunięty `run.json` i wyłączone `Continue`. Niezależny re-review zakończył się `Pass`. Właściciel potwierdził ręczny smoke nowego przycisku `Menu` jako poprawny; wielokrotne kliknięcie i nawigacja klawiaturą mają pokrycie automatyczne, ale nie były osobno potwierdzone ręcznie. Pełny raport: [`Validation/M1.11.md`](Validation/M1.11.md).

### Bramka M1

M1 jest zaliczony, gdy istnieje dokładnie jeden właściciel profilu i runu, przejścia lifecycle są jawne, save v1 przechodzi test uszkodzenia/backup, restart sceny i aplikacji nie przenosi danych do niewłaściwej warstwy ani nie rerolluje zatwierdzonej planszy, podstawowy ruch pozostaje kafelkowy i jednoznaczny, a z terminalnego widoku można wrócić do menu bez rozpoczęcia nowego runu.

---

# M2 — Persistent Atlas Prototype

---

## `M2.1` — Katalog świata: stabilne ID i definicja pięciodniowego grafu

| Status | Priorytet | Powiązany kontrakt |
| --- | --- | --- |
| `Done` | P0 | sekcje 4, 5, 6.1, 7.1, 7.2, 7.5, 8, 20 i 21.1 |

**Rationale:** Wiedza może być trwała tylko wtedy, gdy opisuje ten sam świat pomiędzy runami. Stały, mały graf pozwala sprawdzić obietnicę atlasu przed produkcją dziesięciu lub czterdziestu dni contentu.

**Cel w jednym zdaniu:** Utworzyć jedno źródło prawdy opisujące, jakie stałe miejsca istnieją w świecie, jakimi drogami są połączone i pod jakimi ID mogą się do nich odwoływać run, profil oraz późniejszy atlas.

**Jak rozumieć tę kartę:** M2.1 definiuje katalog świata, a nie stan konkretnej wyprawy. `NodeId` oznacza to samo miejsce we wszystkich runach, nawet jeśli lokalna plansza, łupy lub zombie zostaną wygenerowane ponownie. `EdgeId` oznacza tę samą możliwość podróży między dwoma miejscami. Kolejność elementów w assetach, indeks listy, nazwa sceny, tekst wyświetlany graczowi ani Unity GUID nie są ich tożsamością.

**Obecne zachowanie:** `RunState` i `ProfileState` potrafią przechować tekstowe ID, a `GameManager` zna zahardkodowane ID startu, ale nie istnieje definicja świata rozstrzygająca, które węzły i drogi istnieją, jak są połączone oraz jakie mają stabilne właściwości. Sekwencyjne poziomy nie modelują alternatywnych tras ani różnicy między stałym miejscem świata a ponownie generowaną planszą.

**Oczekiwany rezultat:** Czysty, tylko do odczytu model grafu oraz jedna ręcznie przygotowana definicja prototypowego świata. Kod korzystający z modelu potrafi bez ładowania sceny:

- znaleźć węzeł lub drogę po stabilnym ID;
- odczytać start i cel prototypu;
- pobrać drogi wychodzące z węzła oraz ich cele;
- odróżnić stałą topologię świata od danych bieżącego runu i planszy.

**Minimalny kontrakt danych:** Nazwy typów mogą zostać dopasowane do konwencji projektu, ale model MUSI reprezentować poniższe informacje.

| Definicja | Minimalne dane | Znaczenie |
| --- | --- | --- |
| Świat | stabilne `WorldDefinitionId`, dodatni `Version`, `StartNodeId`, jawny cel prototypu, kolekcje węzłów i dróg | identyfikuje wersję stałego makrografu, do której odnosi się profil |
| Węzeł | tekstowe `NodeId`, pozycja atlasowa, warstwa dystansu, rodzaj miejsca oraz klucz rodziny biomu | opisuje stałe miejsce; pozycja atlasowa nie jest pozycją `Transform` ani kaflem planszy |
| Droga | tekstowe `EdgeId`, `FromNodeId`, `ToNodeId`, kierunek świata oraz dane lub klucz wskazówki | opisuje kierunkową możliwość podróży; droga powrotna, jeśli istnieje, musi być reprezentowana jawnie |

Nazwy wyświetlane graczowi, tekst wskazówki i biome content mogą być placeholderami. Stabilne ID są jawnymi, czytelnymi stringami i nie są wyliczane z indeksu, pozycji ani nazwy assetu.

**Minimalny kształt prototypowego fixture:**

- jeden jawny start na południu;
- placeholder landmarku jako jawny cel w okolicy piątego dnia;
- co najmniej dwa osobne miejsca, w których bieżący węzeł ma więcej niż jedną drogę wychodzącą;
- co najmniej jedno ponowne złączenie alternatywnych tras;
- przynajmniej jedna pełna trasa od startu do celu oraz brak wymagania odwiedzenia wszystkich węzłów;
- kierunki i pozycje atlasowe czytelnie pokazujące zasadniczy ruch z południa na północ.

W tym fixture dzień oznacza jedno przejście krawędzi. Diagram i test topologii mają pokazać, po ilu przejściach każda zamierzona trasa dociera do landmarku; sformułowanie „około pięciu dni” nie oznacza pięciu węzłów ani pięciu scen.

**Zakres:**

- czyste definicje świata, węzła i drogi bez zależności od scen, prefabów, `MonoBehaviour`, `GameObject` ani `Transform`;
- API lookupu po ID i odczytu dróg wychodzących, bez ujawniania modyfikowalnych kolekcji;
- jedna ręcznie utworzona, data-driven definicja prototypowego grafu pod `/Assets/GameData/World/**` oraz kod potrzebny do zmaterializowania jej jako czystego modelu;
- skupione testy EditMode opisujące znane ID, połączenia i trasy tego fixture.

Topologia nie może być drugi raz zahardkodowana w `GameManager`, scenie ani UI. Jeżeli dane authoringowe używają typu Unity, granica ładowania przekazuje do domeny zwykłe wartości i nie zapisuje Unity object references w `ProfileState` ani `RunState`.

**Granice względem kolejnych kart:**

- M2.1 dostarcza dane i podstawowy odczyt; M2.2 dostarczy wielobłędowy walidator produkcyjny dla dowolnej definicji grafu;
- M2.1 nie zmienia booleanowych odkryć w pełny model wiedzy; stany `Unknown`–`Visited` i ich persistence należą do M2.3;
- M2.1 nie wybiera trasy, nie przesuwa runu, nie zwiększa dnia i nie zapisuje checkpointu; ten przepływ należy do M2.4–M2.5;
- M2.1 nie renderuje mapy ani nie odsłania graczowi topologii; prezentacja należy do M2.6.

**Non-goals:** Bez losowego makrografu, pełnego walidatora z M2.2, zmian schematu discovery, logiki podróży, UI mapy, finalnej narracji, biome artu, generacji lokalnych plansz i migracji istniejącego prototypu na wiele światów.

**Zależności:** Bramka M1.

**Dozwolony obszar plików:** `/Assets/Scripts/Core/World/**`, `/Assets/GameData/World/**`, EditMode tests i `.meta`.

**Kryteria akceptacji:**

1. Każdy węzeł i każda droga fixture mają niepuste, unikalne stabilne ID, a wszystkie końce dróg wskazują istniejące węzły.
2. Lookup po ID oraz odczyt dróg wychodzących działają niezależnie od kolejności danych wejściowych; nieznane ID ma jawnie przetestowany, kontrolowany wynik.
3. Fixture ma dokładnie jeden wskazany start, osiągalny placeholder celu, co najmniej dwa punkty decyzji i co najmniej jedno złączenie; jawny test wymienia oczekiwane połączenia i długości zamierzonych tras.
4. Zmiana kolejności węzłów lub dróg nie zmienia ich tożsamości, połączeń ani wyniku lookupu.
5. Model domenowy nie zależy od scen ani obiektów Unity i nie udostępnia zewnętrznemu kodowi możliwości mutowania definicji po utworzeniu.
6. `WorldDefinitionId` i `Version` fixture mogą zostać jednoznacznie porównane z istniejącymi polami `ProfileState`; karta nie rozszerza jeszcze discovery ani nie mutuje profilu.

**Plan testów:** EditMode dla lookupu poprawnego i nieznanego ID, unikalności ID w fixture, rozwiązywania końców dróg, dróg wychodzących, startu/celu i oczekiwanych tras. Osobny test buduje tę samą definicję z odwróconą kolejnością kolekcji i potwierdza identyczne wyniki. Snapshot topologii ma jawnie wymieniać `NodeId`, `EdgeId`, kierunek i końce krawędzi zamiast opierać się wyłącznie na snapshotcie serializowanego pliku. Testy M2.1 mogą sprawdzać poprawność znanego fixture, ale nie zastępują reużywalnego walidatora i tabeli błędów z M2.2.

**Wpływ na save i kompatybilność:** Bez oczekiwanej zmiany schematu save: istniejące stany już przechowują `WorldDefinitionId`, wersję i tekstowe ID. Od przyjęcia fixture jego opublikowane ID stają się częścią kontraktu zapisu. Zmiana lub usunięcie ID wymaga migracji albo aliasu, a nie cichego przemianowania; niekompatybilna zmiana topologii wymaga podniesienia wersji definicji świata.

**Wymagany handoff:** Czytelny diagram grafu z warstwami dystansu, rejestr stabilnych ID i ich znaczeń, tabela wszystkich dróg `EdgeId → FromNodeId → ToNodeId → kierunek`, wyjaśnienie granicy danych authoringowych i czystego modelu oraz dokładne wyniki testów topologii.

**Validation result:** Unity `6000.3.21f1` focused EditMode `6/6 Passed`; failed, skipped, and inconclusive `0`. The fixture contains 8 nodes, 9 directed edges, two decision points, two route rejoins, and four intended five-edge routes to the landmark. Independent review: `PASS`. Full handoff: [`Validation/M2.1.md`](Validation/M2.1.md).

---

## `M2.2` - Macrograph validator

**Status:** `Done` - writer: `GitHub Copilot`; review 2026-09-13: `PASS`
**Completed:** 2026-09-13 - focused EditMode `20/20 Passed`; integrity gate `PASS`.
**Priority:** P0
**Related contract:** sections 7.1, 7.2, 8, 16, 21.1, and 21.3.

**Rationale:** A broken road can block an entire run or persist discovery for content that cannot be resolved. Validation moves these failures from playtesting and save handling to a fast, deterministic data check.

**Current behavior:** M2.1 materializes an immutable `WorldDefinition`, but its constructors reject malformed values and duplicate IDs immediately. That fail-fast boundary protects runtime lookup, yet it cannot provide an author with all independent problems in one report.

**Expected result:** A pure validator inspects a snapshotted raw graph before `WorldDefinition` construction and returns every independent diagnostic it can establish safely. It may also offer a convenience entry point for an already valid `WorldDefinition`, but malformed authoring data must not require successful runtime-model construction first.

**Validation semantics:**

- every declared node is required and must be reachable from one uniquely resolved start;
- the explicit goal is the only node allowed to have no usable outgoing road; every other such node is an unexpected dead end;
- one day is one directed-edge traversal; the computed day of a node is its shortest directed distance from the start;
- every reachable node's `DistanceLayer` must equal that computed distance;
- the expected goal day is a validation option, not a global constant; the prototype fixture is validated with day `5`;
- duplicate or otherwise ambiguous IDs and roads with unresolved endpoints do not participate in graph traversal;
- a dependent rule is skipped when its prerequisite cannot be resolved uniquely, preventing misleading cascades while preserving unrelated diagnostics.

**Required diagnostic rules:** At minimum: duplicate node ID, duplicate edge ID, missing or unresolved start, missing or unresolved goal, missing edge source, missing edge destination, unreachable node, unexpected dead end, distance-layer mismatch, and goal-day mismatch.

**Diagnostic contract:** Each diagnostic exposes a stable error code, the relevant stable ID or field as its subject, and a readable reason. The result exposes an explicit `IsValid` and a read-only diagnostic collection. Diagnostic order is deterministic and independent of input collection order. Data errors are reported as diagnostics rather than thrown exceptions, and validation never mutates caller-owned collections or elements.

**Scope:** Add Unity-independent raw validation input, result and diagnostic contracts, plus a multi-error graph validator under `/Assets/Scripts/Core/World/Validation/**`. Add focused EditMode fixtures and tests, and record evidence in `/Docs/Validation/M2.2.md`.

**Non-goals:** No narrative-quality scoring, local-board balance checks, graph generation, automatic repair, runtime travel integration, discovery or profile mutation, save-schema changes, UI, or changes to the M2.1 authoring loader.

**Dependencies:** `M2.1`.

**Allowed file area:** `/Assets/Scripts/Core/World/Validation/**`, focused EditMode tests and their `.meta` files, and `/Docs/Validation/M2.2.md`.

**Acceptance criteria:**

1. The production validator accepts the M2.1 prototype with `expectedGoalDay = 5` and returns an empty, valid, read-only result.
2. Every required diagnostic rule has a focused malformed fixture asserting its stable code, subject, and reason.
3. One malformed fixture containing at least a duplicate ID and a broken endpoint returns both independent diagnostics in one call without throwing.
4. Reordering nodes and roads produces an identical ordered diagnostic snapshot.
5. Validation does not mutate source collections or elements, exposes no mutable result collection, and has no Unity dependency.
6. Graph-dependent checks ignore invalid or ambiguous entries and skip only checks whose prerequisites are unresolved; tests prevent duplicate cascade diagnostics.
7. Shortest directed distances drive both per-node layer checks and the optional goal-day check; no route-order or first-path behavior can change the result.

**Test plan:** Focused EditMode coverage for the valid prototype, each rule listed above, simultaneous independent failures, prerequisite/cascade suppression, input reordering, shortest-path selection, omitted versus supplied expected goal day, result immutability, input non-mutation, and referenced-assembly independence. Malformed data must produce results without data-validation exceptions.

**Save and compatibility impact:** No format change. The validator protects later discovery and run writes from referencing nonexistent content, but this card does not yet connect validation to persistence or runtime loading.

**Required handoff:** A `rule -> fixture -> code -> subject -> reason` table, exact focused test results, and explicit evidence for deterministic ordering, cascade suppression, input non-mutation, result immutability, and Unity independence.

**Validation result:** Unity `6000.3.21f1` focused EditMode `20/20 Passed`; failed, skipped, and inconclusive `0`. The validator accepts the M2.1 prototype at expected goal day `5`, reports all required stable diagnostics, preserves independent failures while suppressing only uncertain dependent conclusions, and remains deterministic, read-only, non-mutating, and Unity-independent. Independent confirmation review: `PASS`. Full handoff: [`Validation/M2.2.md`](Validation/M2.2.md).

---

## `M2.3` — Model odkryć atlasu

**Status:** `Done` — completed 2026-09-13; writer: `GitHub Copilot`
**Priorytet:** P0  
**Powiązany kontrakt:** sekcje 5.2, 5.4 i 6.1.

**Rationale:** `Unknown`, `Rumored`, `Sighted` i `Visited` niosą różną ilość informacji. Jeden boolean „odkryte” ujawniłby za dużo albo nie potrafił pokazać postępu.

**Obecne zachowanie:** `ProfileState` utrzymuje typowane, monotoniczne stany discovery węzłów i dróg; persistence schema v2 zapisuje je tekstowo i migruje istniejące ID ze schema v1 do `Sighted`.

**Oczekiwany rezultat:** Profil obsługuje stany węzła `Unknown → Rumored → Sighted → Visited` i drogi `Unknown → Sighted → Traversed`, bez cofania wiedzy.

**Zakres:** Typy, reguły przejść, jawne operacje odkrywania oraz wynik opisujący czy profil faktycznie się zmienił.

**Non-goals:** Bez procentu mapy, fog-of-war lokalnej planszy, UI, fałszywych wskazówek lub automatycznego odsłaniania sąsiadów poza regułą zadania.

**Zależności:** `M2.1` i `M1.3`.

**Dozwolony obszar plików:** Core World/State, persistence mapping jeśli schema tego wymaga, testy.

**Kryteria akceptacji:** Przejścia są monotoniczne i idempotentne; niewłaściwe ID daje kontrolowany błąd; stan trasy runu nie jest zapisywany jako wiedza profilu bez zdarzenia discovery.

**Plan testów:** Pełna tabela przejść w EditMode, round-trip przez schema save i test dwóch runów na jednym profilu.

**Wpływ na save i kompatybilność:** Jeśli schema v1 nie przewidziała stanów, powstaje migracja v1→v2 z jednoznacznym mapowaniem istniejących ID.

**Wymagany handoff:** Macierz przejść i przykład migracji; wskazać każde miejsce, które emituje discovery.

**Validation result:** Unity `6000.3.21f1` post-review focused EditMode `79/79 Passed`; failed, skipped, and inconclusive `0`. Full solution build passed with `0` errors and `2` pre-existing out-of-scope warnings. Independent confirmation review: `PASS`. Full handoff: [`Validation/M2.3.md`](Validation/M2.3.md).

---

## `M2.4` — `WorldMapService` i zdarzenia odkryć

**Status:** `Done` — completed 2026-09-13; writer: `GitHub Copilot` after two interrupted `qwen-developer` sessions
**Priorytet:** P0  
**Powiązany kontrakt:** sekcje 5, 7.1 i 18.

**Rationale:** UI, save i przejście poziomu nie powinny niezależnie decydować, co gracz odkrył. Jedna usługa łączy definicję świata, profil i aktualną pozycję runu.

**Obecne zachowanie:** `WorldMapService` łączy definicję świata, profil i pozycję aktywnego runu; zwraca filtrowany snapshot atlasu i legalne wyjścia oraz koordynuje discovery events i idempotentny autosave profilu bez przejmowania ruchu należącego do M2.5.

**Oczekiwany rezultat:** Usługa zwraca widok mapy ograniczony wiedzą gracza, legalne wyjścia i domenowe zdarzenia discovery, które wyzwalają zapis profilu.

**Zakres:** Query/commands serwisu, reguła ujawniania informacji i integracja z `GameSession` bez grafiki.

**Non-goals:** Bez renderowania, animacji mapy, lokalnej generacji planszy i heurystyki rekomendowania najlepszej trasy.

**Zależności:** `M2.2` i `M2.3`.

**Dozwolony obszar plików:** Core World/Session, persistence orchestration i testy.

**Kryteria akceptacji:** Nieznane węzły nie wyciekają przez query; wszystkie aktualnie dostępne wybory są jednoznaczne; wejście/traversal emituje dokładnie jedno zdarzenie; powtórzenie nie tworzy duplikatu zapisu.

**Plan testów:** EditMode scenariuszy pierwszego i drugiego runu, ukrywania informacji i illegal route; integration test z fake repository.

**Wpływ na save i kompatybilność:** Korzysta z discovery schema `M2.3` i zapisuje profil po rzeczywistej zmianie.

**Wymagany handoff:** Przykładowe odpowiedzi query dla kolejnych stanów wiedzy oraz lista momentów autosave.

**Validation result:** Unity `6000.3.21f1` focused EditMode `10/10 Passed`; failed, skipped, and inconclusive `0`. `HallowBlaze.Core.Session` and `HallowBlaze.Tests.EditMode` builds passed with `0` warnings and errors after restoring generated NuGet assets. The final full solution build passed with `0` errors and `2` pre-existing out-of-scope warnings. Integrity gate and `git diff --check` passed; independent review: `PASS`. Full handoff: [`Validation/M2.4.md`](Validation/M2.4.md).

---

## `M2.5` — Logika wyboru trasy pomiędzy planszami

**Status:** `Done` — completed 2026-09-13; writer: `GitHub Copilot` after two failed delegated validation attempts; independent review: `PASS`
**Priorytet:** P0  
**Powiązany kontrakt:** sekcje 7.1, 7.3, 18 i O-002.

**Rationale:** Atlas ma wpływać na decyzję, a nie być galerią odkryć. Wybór po ukończeniu planszy musi używać trwałej wiedzy, lecz zapisywać wybraną trasę tylko w bieżącym runie.

**Obecne zachowanie:** Reaching Exit opens an explicit, save-backed route choice and blocks gameplay. A legal edge advances the run once and loads the next board only after the run checkpoint succeeds; a raw scene reload does not advance the day.

**Oczekiwany rezultat:** Po wyjściu gracz otrzymuje legalne kierunki, wybiera jeden, zapisuje `currentNodeId`/trasę w runie i dopiero potem uruchamia następną planszę.

**Zakres:** Stan wyboru, komenda `ChooseRoute`, walidacja, integracja lifecycle i placeholder prezentacji możliwy do testowania.

**Non-goals:** Bez finalnego atlas UI, fałszywych podpowiedzi, cofania wyboru po zatwierdzeniu i bez rozstrzygnięcia O-002 w kodzie poza istniejącą rekomendację.

**Zależności:** `M2.4` i `M1.7`.

**Dozwolony obszar plików:** Core World/Session, adapter LevelFlow, testy; scena UI tylko po jawnej zgodzie w karcie aktywnej.

**Kryteria akceptacji:** Nielegalny wybór nie zmienia stanu; poprawny wybór zmienia run raz; crash po zatwierdzeniu wraca do wybranego węzła; profil pamięta traversed edge; brak domyślnego losowego kierunku.

**Plan testów:** EditMode wszystkich krawędzi grafu, podwójnego submitu i błędnego ID; PlayMode przejścia dwóch węzłów i restartu pomiędzy nimi.

**Wpływ na save i kompatybilność:** The existing run schema v1 already stores the current node, day, and route, so no DTO migration is required. Traversal discovery remains in profile schema v2 and the chosen run checkpoint remains independently resumable.

**Wymagany handoff:** Sekwencja zdarzeń od exit do rozpoczęcia nowej planszy oraz punkty zapisu profilu/runu.

**Validation result:** Unity `6000.3.21f1` focused EditMode `54/54 Passed` and final lifecycle PlayMode `12/12 Passed`; failed, skipped, and inconclusive `0`. The final solution build passed with `0` errors and `2` pre-existing warnings. Exact baseline restoration for Unity-mutated `ProjectSettings` and the recovered test `.meta`, closed-scope integrity, and `git diff --check` passed. Independent final review: `PASS`. Full handoff: [`Validation/M2.5.md`](Validation/M2.5.md).

---

## `M2.6` — Pierwszy ekran atlasu

**Status:** `Done` — prototype accepted 2026-09-15; transactional New Game reset validated and independently reviewed; detailed `Visited` semantics and comprehension testing deferred to a later atlas-design task
**Priorytet:** P0  
**Powiązany kontrakt:** sekcje 5.2, 5.4, 7.3 i 18.

**Rationale:** Główna hipoteza jest percepcyjna: gracz ma zobaczyć fizyczny postęp uzupełniającej się mapy i odróżnić go od bieżącej trasy. Sam poprawny model tego nie potwierdzi.

**Obecne zachowanie:** Brak widoku makromapy i języka wizualnego stanów odkrycia.

**Oczekiwany rezultat:** Ekran pokazuje wyłącznie dozwolone informacje, rozróżnia cztery stany węzłów i trzy stany dróg oraz wyróżnia bieżącą pozycję i legalne kierunki.

**Zakres:** Funkcjonalny UI prototypowy, dostępne etykiety/ikony, wybór trasy i komunikat nowego odkrycia. Dane płyną tylko z `WorldMapService`.

**Non-goals:** Bez finalnego artu, swobodnego pan/zoom dla dużej kampanii, procentu ukończenia, animowanej pogody i ukrytej topologii renderowanej „na zapas”.

**Zależności:** `M2.5` oraz zaakceptowana O-004 określająca platformę referencyjną i minimalny input/layout.

**Dozwolony obszar plików:** `/Assets/Scripts/Presentation/Atlas/**`, dedykowana scena/prefab/UI assets, testy i `.meta`. The accepted closeout fix also covers the menu launch mode, profile-reset persistence boundary, and their focused tests.

**Kryteria akceptacji:** Stan nie opiera się wyłącznie na kolorze; ukryty node nie zdradza nazwy/typu; wszystkie legalne wybory są dostępne z klawiatury/myszy; ponowne otwarcie mapy nie mutuje stanu; drugi run pokazuje odkrycia pierwszego.

**Plan testów:** PlayMode dla mapowania wszystkich stanów i inputu; ręczny test w standardowej rozdzielczości oraz z wyłączonymi animacjami; krótki playtest rozumienia legendy.

**Wpływ na save i kompatybilność:** UI nie zapisuje własnych danych; obserwuje profile/run DTO.

**Wymagany handoff:** Screenshoty każdego stanu, lista zastosowanych sygnałów innych niż kolor i wyniki krótkiego testu rozumienia.

**Current validation:** Focused atlas PlayMode `1/1 Passed`; New Game atlas-reset PlayMode `1/1 Passed`; transactional persistence EditMode `1/1 Passed`, pre-commit snapshot failure `1/1 Passed`, and replace-failure rollback `2/2 Passed`; full lifecycle PlayMode `13/13 Passed`; full EditMode `172/172 Passed`; final solution build passed with `0` errors and two pre-existing warnings. A `1920x1080` PC smoke verified five known nodes, three known edges, one keyboard-focused legal route, and animations disabled. The earlier broader PlayMode run reached `37/39 Passed`; its two failures are pre-existing infrastructure-test issues outside the `Main`-scene atlas bootstrap. The original atlas review and final transactional closeout re-review both passed with no findings. The user accepted the current map as a functional prototype; detailed legend comprehension is deferred until the exact `Visited` semantics are designed. Full evidence: [`Validation/M2.6.md`](Validation/M2.6.md).

---

## `M2.7` — World node-to-board adapter

**Status:** `Done` — implementation accepted 2026-09-16 after lifecycle startup-block review fix
**Priority:** P0
**Related contract:** sections 5, 7.1, 7.2, 9, and 21.5.

**Rationale:** The world graph and a local board have different identities and lifetimes. A board must represent one specific world node in one specific run, while the legacy `BoardManager` currently understands only a numeric level and a seed. This ticket introduces an explicit compatibility boundary without pulling the model-first board rewrite from M3/M4 into M2.

**Current behavior:** `GameManager` calls `BoardManager.SetupScene(currentDay, boardSeed)`. The stable node ID and its world definition never cross that boundary, the day is implicitly reused as enemy difficulty, and board completion is reported through separate direct calls for exit and death rather than one explicit result contract.

**Expected outcome:** Entering the active run's current node creates an immutable `BoardRequest`, resolves the matching `WorldNodeDefinition`, and passes the request through a thin adapter to the existing board setup. The board boundary reports exactly one `BoardOutcome`; the game flow translates that outcome into route choice or run death handling.

**Required flow:**

```text
RunState + WorldNodeDefinition
→ BoardRequest factory/adapter
→ legacy BoardManager setup
→ active local board
→ BoardOutcome
→ GameManager/session flow
	├─ ExitReached → begin route choice; do not advance the day or reload the scene
	└─ PlayerDied  → persist profile changes and close the run; do not offer a route
```

**`BoardRequest` contract:**

- stable `worldNodeId` resolved from the active `RunState` against the loaded world definition;
- stable `runId`, `runSeed`, and the deterministic local `boardSeed` already derived by `RunState.GetBoardSeed()`;
- `currentDay`, carried as run context rather than interpreted as the board's identity;
- node `placeKind` and `biomeFamily`, even if the legacy generator cannot use them yet;
- `legacyDifficultyLevel = max(1, currentDay)`, used only by the existing logarithmic enemy-count formula. This preserves zero enemies on the initial day and the current curve from day 1 onward while avoiding `log(0)`; the compatibility value must not enter the world or persistence models.

**`BoardOutcome` contract:**

- every outcome identifies its source with the immutable request tuple `runId + worldNodeId + currentDay + boardSeed`, allowing the active handler to reject results from a previous run or board;
- `ExitReached` for the active request;
- `PlayerDied` for the active request, with the current `Starvation` or `HealthDepleted` reason required by the existing presentation;
- no route ID, next-node mutation, day increment, scene reload, or save operation performed by `BoardManager` itself.

**Scope:** Add the request/outcome contracts, a request factory or equivalent pure mapping, and a thin Unity-facing adapter around the current `BoardManager`. Replace the direct `SetupScene(level, seed)` call with the request path. Route the existing exit and death signals through one guarded outcome handler while preserving the M2.5 route-choice and checkpoint sequence.

**Ownership boundaries:** `RunState` remains authoritative for run ID, run seed, day, current node, and deterministic board seed. `WorldDefinition` remains authoritative for place kind and biome family. The adapter only translates these values. `BoardManager` creates the current legacy board. `WorldMapService` remains the sole route/day mutation path and persists profile discoveries plus the committed route checkpoint. `RunLifecycleService` owns start, continue, exit-to-menu, death, and win persistence. The adapter and `BoardManager` perform no persistence.

**Non-goals:** No `BoardState`/`BoardBlueprint` rewrite, generator validation, mid-board snapshot, board-size change, new zombie behavior, tools, landmarks, biome-specific content, or difficulty rebalance. Do not move route selection, day advancement, or persistence into `BoardManager`.

**Dependencies:** `M2.5`; use the deterministic board seed and single route-commit path already provided by M1/M2 state and session work.

**Allowed file area:** Session/World board-boundary contracts and adapters, `BoardManager.cs`, `GameManager.cs`, focused tests, and only the serialized references strictly required by that integration. Scene or prefab edits require explicit approval in the active ticket.

**Acceptance criteria:**

- board startup fails explicitly before generation when there is no active run or its `worldNodeId` cannot be resolved;
- every successful startup can be identified by stable node ID and deterministic board seed;
- re-entering the same saved board boundary produces the same request and seed without advancing the day;
- choosing a route produces a request for the newly committed node and day, with a correspondingly derived seed;
- `ExitReached` begins route choice but does not itself reload the scene, mutate the route, advance the day, or save;
- `PlayerDied` closes the run without opening route choice;
- a stale or duplicate outcome cannot trigger a second state transition or persistence call;
- ordinary 8×8 boards remain playable and retain the current enemy-count behavior through the isolated legacy mapping;
- `BoardManager` no longer receives a bare `level` value as the identity of a newly started board.

**Test plan:** EditMode tests cover complete request mapping, unknown node rejection, stable seed reproduction, changed node/day/seed inputs, and legacy difficulty mapping. PlayMode tests cover startup for two different nodes, scene restart at the same saved boundary, one `ExitReached`, one `PlayerDied` for each existing death reason, and duplicate/stale outcome rejection. The focused lifecycle tests must also prove that route choice remains the only place that advances the day.

**Save and compatibility impact:** No schema migration is expected. Run schema v1 already stores `runSeed`, `currentDay`, and `worldNodeId`, and `boardSeed` is derived rather than persisted. Continue resumes at the last saved between-board boundary and regenerates the same local board request. Mid-board state remains intentionally unsaved.

**Required handoff:** Provide a macro/local boundary diagram, the final field lists for `BoardRequest` and `BoardOutcome`, evidence that each outcome is handled once, and a list of temporary legacy dependencies to remove in M3/M4, including numeric difficulty mapping and direct prefab instantiation.

**Implementation handoff:** `BoardRequest` is defined in `Core.Session` and carries `runId`, `runSeed`, `worldNodeId`, `currentDay`, `boardSeed`, `placeKind`, `biomeFamily`, and `legacyDifficultyLevel`. `BoardOutcome` carries the originating request identity and is guarded by `GameManager` against stale or duplicate handling. The macro/local boundary is `RunState + WorldNodeDefinition → BoardRequest → BoardManager.SetupScene → BoardOutcome → GameManager/session flow`; the adapter and `BoardManager` do not mutate route, day, or persistence. Temporary legacy dependencies retained for M3/M4 are the numeric difficulty mapping and direct prefab instantiation in `BoardManager`.

**Validation result:** Focused `BoardFlowContractsTests` `7/7 Passed`; full EditMode `179/179 Passed`; focused `GameSessionLifecycleTests` `17/17 Passed`, including two-node route flow, restart boundary, stale/duplicate outcomes, both death reasons, and the real startup failure path after `OnRunStarted`. Final solution build passed with `0` errors and two pre-existing warnings. `git diff --check`, exact allowlist integrity, required `.meta` files, and no drift in `Packages`, scenes, prefabs, persistence, or `ProjectSettings` pasna jakim branchu właśnie jesteśmy?sed. Final Lead/Reviewer review found and fixed startup input-window regressions; post-fix validation passed. The independent reviewer agent was unavailable in the final configuration, so the final acceptance review was performed by the coordinating Lead.

---

## `M2.8` — Dowód trwałości atlasu między runami

**Status:** `Done` — completed 2026-09-22; writer: `GitHub Copilot`  
**Priorytet:** P0  
**Powiązany kontrakt:** sekcje 4, 5, 6 i bramka atlasu z sekcji 22.

**Rationale:** To najwcześniejszy moment, w którym można sfalsyfikować główną hipotezę produktu bez budowania narzędzi, biomów i finału.

**Obecne zachowanie:** Elementy atlasu mogą działać osobno, lecz nie ma jednego testu pełnej pętli dwóch runów.

**Oczekiwany rezultat:** Test i ręczny scenariusz dowodzą, że pierwsza wyprawa odkrywa trasę, śmierć czyści run, a druga wyprawa widzi atlas i może podjąć lepszy wybór.

**Zakres:** Integracyjny fixture pięciodniowego grafu, automatyczna sekwencja dwóch runów i skrypt moderowanego playtestu.

**Non-goals:** Bez deklarowania sukcesu rynkowego, rozszerzania grafu, finalnego artu i trwałych bonusów mocy.

**Zależności:** `M2.1`–`M2.7`.

**Dozwolony obszar plików:** Testy, fixtures i `/Docs/Validation/M2.8.md`; poprawki produkcyjne wymagają powrotu do właściwej karty.

**Kryteria akceptacji:** Automatyczny test przechodzi po restarcie repozytorium save; skrypt playtestu mierzy rozumienie trwałości i użycie wiedzy; odkrycia nie zdradzają nieodwiedzonych tras.

**Plan testów:** EditMode/PlayMode pełnej pętli, ręcznie co najmniej trzy sesje obserwacyjne; zanotować nie tylko deklaracje, ale faktyczny wybór w drugim runie.

**Wpływ na save i kompatybilność:** Weryfikuje aktualną wersję schema; używa wyłącznie profili testowych.

**Wymagany handoff:** Wyniki każdej sesji, obserwowane błędne modele mentalne i rekomendacja `Proceed`, `Revise` albo `Stop` dla M3. Bez zmiany kontraktu na podstawie pojedynczego testera.

### Bramka M2

M2 jest zaliczony, gdy pięciodniowy graf przechodzi walidację, discovery pozostaje po śmierci i co najmniej część testerów faktycznie wykorzystuje wcześniejszą wiedzę w kolejnym runie. Jeśli mapa jest odbierana wyłącznie jako ekran wyboru poziomu, należy poprawić informację lub strukturę przed M3.

---

# M3 — Deterministic Tactical Core

---

## `M3.1` — Stabilne typy siatki i encji

**Status:** `Done` - completed 2026-09-23; accepted by Lead after independent review.

**Priorytet:** P0  
**Powiązany kontrakt:** sekcje 8, 9.1, 11.1 i 21.1–21.3.

**Rationale:** Resolver, generator, AI i solver muszą mówić tym samym językiem pozycji oraz tożsamości. `Transform`, indeks listy i Unity `InstanceID` nie są stabilnym stanem domenowym ani bezpiecznym ID save'a.

**Obecne zachowanie:** Pozycje wynikają głównie z obiektów sceny i fizyki 2D, a przeciwnicy są rejestrowane jako komponenty.

**Oczekiwany rezultat:** Czyste typy `GridPosition`, `Direction`, `EntityId`, `EntityKind` oraz jawne zasady sąsiedztwa działają bez Unity.

**Zakres:** Niemutowalne value types, porównywanie, stabilne sortowanie, konwersje tylko w adapterze prezentacji oraz testy granic.

**Non-goals:** Bez ruchu, pathfindingu, generatora, serializacji scen i finalnej reprezentacji wszystkich rodzajów terenu.

**Zależności:** Bramka M2.

**Dozwolony obszar plików:** `/Assets/Scripts/Core/Board/Primitives/**`, testy EditMode i `.meta`.

**Kryteria akceptacji:** Równość/hash są deterministyczne; brak zależności od `UnityEngine`; kolejność encji nie zależy od kolejności utworzenia obiektów; niedozwolona pozycja jest odrzucana przez jawny boundary, nie collider.

**Plan testów:** EditMode dla równości, hashowania, kierunków, sąsiedztwa, granic i stabilnego sortowania.

**Wpływ na save i kompatybilność:** `EntityId` runtime nie musi przetrwać kolejnej planszy; ID contentu nadal są tekstowe. Ewentualny zapis pozycji pojawi się dopiero w Deferred `M9.1`.

**Wymagany handoff:** Krótki kontrakt wartości i lista adapterów, które później zastąpią odczyt `Transform`.

**Validation result:** Unity `6000.3.21f1`, focused EditMode filter `HallowBlaze.Tests.EditMode.BoardPrimitivesTests`: `15/15 Passed`, `0 failed`, exit code `0`. The primitives assembly also compiled successfully. Independent `qwen-reviewer` verdict: `PASS`.

**Value contract:** Immutable primitives have deterministic equality, hashing, and ordering without Unity dependencies. Positive Y points north; cardinal neighbors use north/east/south/west order. Coordinate overflow throws instead of wrapping. Inclusive `GridBounds` accepts every cell of the default 8x8 board, including its perimeter, and `RequireContains` rejects positions outside it. `EntityId` is board-local; callers own unique, deterministic assignment independently of view creation order.

**Adapter handoff:** Future work will replace position reads in `MovingObject` and `Enemy` with domain queries, keep grid-to-view conversion in the `BoardManager` presentation boundary, and route `PlayerScript` input through commands. These adapters and existing gameplay were not changed in M3.1.

---

## `M3.2` — Warstwowy `BoardState`

**Status:** `Done` - completed 2026-09-23; writer: `GitHub Copilot`
**Priorytet:** P0  
**Powiązany kontrakt:** sekcje 8, 9.1, 11.1 i 21.1.

**Rationale:** Teren, przeszkoda, przedmiot i aktor mogą współistnieć na polu oraz zmieniać się niezależnie. Jedna tablica GameObjectów utrudni pchanie głazu, dół, otwartą bramę i solver.

**Obecne zachowanie:** Autorytatywny stan wynika z colliderów, obiektów oraz pól komponentów takich jak `Wall`.

**Oczekiwany rezultat:** Czysty `BoardState` posiada rozmiar, warstwy terrain/obstacle/item/actor, indeks encji i bezpieczne query/mutacje respektujące inwarianty.

**Zakres:** Model 8×8 bez narzuconego bezpiecznego obwodu, podstawowe typy istniejącego contentu, immutable definitions oraz jawny mutable state planszy.

**Non-goals:** Bez prezentacji, generatora, AI, hałasu, narzędzi, pełnego HP przeszkód i zmiany assetów sceny.

**Zależności:** `M3.1`.

**Dozwolony obszar plików:** `/Assets/Scripts/Core/Board/State/**`, testy i fixtures.

**Kryteria akceptacji:** Nie można umieścić dwóch aktorów na jednym polu; warstwy nie nadpisują się; lookup ID i pozycji jest spójny po mutacji; clone/snapshot nie współdzieli kolekcji; model działa w teście bez Unity.

**Plan testów:** EditMode dla dodawania/usuwania/przenoszenia, konfliktów warstw, granic, clone i inwariantów.

**Wpływ na save i kompatybilność:** Brak mid-board save. Model ma być możliwy do snapshotu, ale DTO nie jest częścią ticketu.

**Wymagany handoff:** Diagram warstw i lista stanów nadal tymczasowo pozostających w widokach.

**Validation result:** Unity `6000.3.21f1`, focused EditMode filter `HallowBlaze.Tests.EditMode.BoardStateTests`: `6/6 Passed`, `0 failed`, `0 skipped`, `0 inconclusive`. Independent `qwen-reviewer` verdict: `PASS`.

**Layer contract:**

```text
GridPosition
|- Terrain  (maximum one entity)
|- Obstacle (maximum one entity)
|- Item     (maximum one entity)
`- Actor    (maximum one entity)

EntityId -> BoardEntityState (globally unique within the board)
```

Different layers may coexist at one position. `BoardState` owns both the global ID index and per-layer occupancy indexes; rejected add, move, and remove operations leave them unchanged. Query snapshots are detached and ordered deterministically, while `Clone()` creates independent mutable collections.

**Legacy-state handoff:** `BoardManager` still owns transform-based grid allocation and prefab generation; `Wall` still owns obstacle HP and existence; `Enemy` still owns target selection, skip cadence, and transform position; `PlayerScript` still owns transform position and item-trigger state. Migrating those view-owned values belongs to later board integration tickets.

---

## `M3.3` — `PlayerCommand`, `TurnResult` i `GameEvent`

**Status:** `Done` - completed 2026-09-26; writer: `qwen-developer`, completion fixes: `GitHub Copilot`
**Priorytet:** P0  
**Powiązany kontrakt:** sekcje 9, 10 i 21.2.

**Rationale:** Jedna reprezentacja intencji i wyniku pozwala oddzielić zasady od animacji. Bez niej input, AI, UI i coroutine mogą ponownie policzyć tę samą akcję.

**Obecne zachowanie:** Input bezpośrednio wywołuje zachowanie `MonoBehaviour`, a wynik jest rozproszony pomiędzy ruch, coroutine, zasoby i collidery.

**Oczekiwany rezultat:** Jawne komendy co najmniej `Move`, `Wait`, `Interact` oraz wyniki `Rejected`/`Accepted` z uporządkowanym `GameEvent[]`.

**Zakres:** Dyskryminowane typy komend, kody odrzucenia, kontrakt kosztu tury i minimalny katalog zdarzeń do obecnej planszy.

**Non-goals:** Bez implementacji narzędzi, pełnej fazy zombie, animacji i sieciowego event busa.

**Zależności:** `M3.2`.

**Dozwolony obszar plików:** `/Assets/Scripts/Core/Turns/Contracts/**`, testy EditMode.

**Kryteria akceptacji:** Rejected zawsze ma stabilną przyczynę i nie deklaruje kosztu; Accepted jawnie mówi, że zużywa turę; kolejność events jest stabilna; kontrakty nie zawierają referencji Unity.

**Plan testów:** EditMode dla konstrukcji wszystkich wariantów, semantyki kosztu i stabilnej kolejności.

**Wpływ na save i kompatybilność:** Komendy nie są jeszcze trwałym replay formatem; wszelkie ID w zdarzeniach muszą być stabilne w obrębie planszy.

**Wymagany handoff:** Tabela command → możliwe result codes → events oraz lista celowo niezaimplementowanych komend.

**Validation result:** Unity `6000.3.21f1`, focused EditMode filter `HallowBlaze.Tests.EditMode.TurnContractsTests`: `9/9 Passed`, `0 failed`, `0 skipped`, `0 inconclusive`. Independent `qwen-reviewer` verdict: `PASS` with no findings.

**Contract handoff:**

| Command | Generic rejection codes | Accepted events |
| --- | --- | --- |
| `MoveCommand` | `InvalidState`, `OutOfBounds`, `Blocked` | ordered `EntityMovedEvent` |
| `WaitCommand` | `InvalidState` | ordered `EntityWaitedEvent` |
| `InteractCommand` | `InvalidState`, `InvalidTarget`, `NoInteractionAvailable` | ordered `InteractionPerformedEvent` |
| unsupported `PlayerCommand` | `InvalidCommand` | none |

Every accepted result consumes exactly one turn. Every rejected result consumes no turn and carries no events. Event collections are defensively copied, read-only, null-free, and retain resolver order. Board references use board-local `EntityId` values and immutable grid primitives.

Tool use, pickup semantics, zombie phases, additional commands, the resolver, presentation, animation, and an event bus remain intentionally unimplemented. Commands are not a durable replay or save format.

---

## `M3.4` — Resolver ruchu, `Wait` i podstawowej interakcji

**Status:** `Done` - completed 2026-09-27; writer: `GitHub Copilot`

**Priorytet:** P0  
**Powiązany kontrakt:** sekcje 9 i 10.

**Rationale:** Walidacja i skutek muszą korzystać z jednego modelu. Czysty resolver usuwa `Physics2D.Linecast` jako źródło prawdy i gwarantuje, że odrzucona akcja jest bezpłatna.

**Obecne zachowanie:** `MovingObject` i collidery decydują o możliwości ruchu, a koszt może być naliczany przez komponent gracza.

**Oczekiwany rezultat:** Czysty resolver przyjmuje `BoardState`, `RunState` i komendę, a zwraca nowy wynik/mutacje oraz events dla ruchu, wait, blokady, wyjścia i prostego collect/interact.

**Zakres:** Jedna kratka ortogonalnie, jawne walkability, koszt zaakceptowanej akcji, nagroda przed kosztem i early result dla exit/death.

**Non-goals:** Bez fazy zombie, pchania, narzędzi, losowego hit chance, diagonali i animacji.

**Zależności:** `M3.3` oraz decyzja O-003 tylko dla semantyki testowego pickup; jeśli nie jest potrzebny, pickup pozostaje poza kartą.

**Dozwolony obszar plików:** Core Board/Turns/State i testy EditMode.

**Kryteria akceptacji:** Jedna komenda zmienia najwyżej jedno pole gracza; invalid target nie zmienia żadnego stanu; accepted action nalicza koszt dokładnie raz; poprawna nagroda może uratować przed głodem; wejście na exit emituje jawny outcome.

**Plan testów:** Tabela przypadków wolne/zablokowane/out of bounds/wait/pickup/exit/death, immutability odrzuconego wyniku i powtórzenie tych samych danych.

**Wpływ na save i kompatybilność:** Modyfikuje tylko aktywny model run/board. Run save na granicy planszy pozostaje zgodny.

**Wymagany handoff:** Macierz komend i kosztów; wskazać roboczą semantykę O-003 albo potwierdzić, że jej nie implementowano.

**Validation result:** Unity `6000.3.21f1`, focused EditMode filter `HallowBlaze.Tests.EditMode.MovementResolverTests`: `14/14 Passed`, `0 failed`, `0 skipped`, `0 inconclusive`; full EditMode: `223/223 Passed`, `0 failed`, `0 skipped`, `0 inconclusive`. The pure domain graph and focused test file also compiled independently through Roslyn against `netstandard2.1`. Independent `qwen-reviewer` verdict: `PASS` with no findings.

**Resolver handoff:**

| Command | Accepted cost | Rejection codes | Ordered accepted events |
| --- | --- | --- | --- |
| `MoveCommand` | exactly one turn and `1` Food | `InvalidState`, `OutOfBounds`, `Blocked` | `EntityMoved`, optional `ItemCollected` + `FoodRestored`, `ActionCostApplied`, then `PlayerStarved` or optional `ExitReached` |
| `WaitCommand` | exactly one turn and `1` Food | `InvalidState` | `EntityWaited`, `ActionCostApplied`, optional `PlayerStarved` |
| `InteractCommand` | exactly one turn and `1` Food | `InvalidState`, `InvalidTarget`, `NoInteractionAvailable` | `InteractionPerformed`, `ActionCostApplied`, optional `PlayerStarved` |
| null or unsupported `PlayerCommand` | none | `InvalidCommand` | none |

Movement requires explicit walkable terrain, rejects non-walkable obstacles and actor occupancy, and changes the player position by exactly one orthogonal cell. Interaction requires an existing explicitly interactable target on the player's cell or one orthogonal cell away. Every rejection occurs before board or run mutation.

Food pickup follows resolved O-003: entering a food item's cell removes it and restores its explicit reward before the action cost; non-food items remain for explicit interaction. Terminal ordering follows resolved O-002: starvation after the cost stops resolution before `ExitReached`, while food collected during the same move may keep the player alive and allow the exit outcome. Zombie phases, tool effects, pushing, animation, presentation, and legacy `MonoBehaviour` integration remain intentionally outside M3.4.

---

## `M3.5` — Centralny `TurnController`

**Status:** `Done` - completed 2026-09-29; accepted by Lead after independent `qwen-reviewer` review (`PASS`).
**Priorytet:** P0  
**Powiązany kontrakt:** sekcja 10 oraz O-002.

**Rationale:** Priorytet nagrody, kosztu, śmierci, wyjścia, intentów i środowiska jest regułą gry. Jawny kontroler umożliwia deterministyczne testy oraz zatrzymuje późniejsze fazy po końcu planszy.

**Obecne zachowanie:** Kolejność integracyjna nadal zależy od callbacków, coroutine i flag w `GameManager`; O-002 jest rozstrzygnięte w kontrakcie i zaimplementowane w resolverze M3.4.

**Oczekiwany rezultat:** Kontroler realizuje dokładnie dziewięć faz z kontraktu, posiada blokadę wejścia i zwraca jeden `TurnResult` do prezentacji. It orchestrates a resolved player phase without enumerating a closed list of concrete command types or hard-coding the current `Food == 1` policy.

**Zakres:** Faza gracza, early terminal checks zgodne z rozstrzygniętym O-002, placeholder fazy zablokowanych intentów, środowisko i ponowne planowanie. Define one validation-before-mutation/atomic-result boundary that later composite commands can reuse.

**Non-goals:** Bez zaawansowanego AI, real-time input buffering, animacji, narzędzi i pogody. No backpack, quick-pocket use, satiety rebalance, or generic transaction framework beyond the boundary required by this card.

**Zależności:** `M3.4` oraz zaakceptowana decyzja O-002 wpisana do `GameDesignContract.md`.

**Dozwolony obszar plików:** `/Assets/Scripts/Core/Turns/**`, testy i ewentualna aktualizacja kontraktu wykonana przed ticketem przez Coordinatora.

**Kryteria akceptacji:** Fazy mają stałą kolejność; rejected command kończy się bez tury; accepted command wykonuje jedną pełną turę; death/exit zatrzymuje dalsze fazy zgodnie z O-002; drugi resolver nie może rozpocząć się równolegle; a nowy testowy typ komendy może przejść tę samą ścieżkę bez modyfikowania orkiestracji faz.

**Plan testów:** EditMode każdej ścieżki terminalnej i kolejności events, w tym simultaneous exit/starvation; test reentrancy.

**Wpływ na save i kompatybilność:** Brak zmiany schema; outcome jest zapisywany przez istniejący lifecycle po zakończeniu planszy.

**Wymagany handoff:** Chronologiczny log przykładowych tur oraz odniesienie do rozstrzygniętej O-002.

### Implementation handoff (2026-09-29)

[TurnController](../Assets/Scripts/Core/Turns/Resolution/TurnController.cs) owns one board's synchronous resolution boundary and returns one immutable `TurnResult`. [IPlayerPhaseResolver](../Assets/Scripts/Core/Turns/Resolution/IPlayerPhaseResolver.cs) validates the entire command before mutation and resolves phases 1-4: validation, direct effects/rewards, one action cost, and immediate terminal outcomes. The existing `TurnResolver` implements this contract. Orchestration does not enumerate concrete commands or impose a fixed cost; a custom command with cost 2 is covered by tests. This boundary does not provide exception rollback.

After the first terminal check, [TurnPhaseHandlers](../Assets/Scripts/Core/Turns/Resolution/TurnPhaseHandlers.cs) supplies phase 5 (locked intents), phase 6 (environment), and phase 8 (next intents); defaults are no-ops. Phase 7 checks terminal outcomes after the environment. Phase 9 releases the resolution lock in `finally`, including rejection and exceptions. Concurrent and reentrant commands return `InvalidState` without effects. Terminal results stop later phases and latch the board closed. Health depletion or an explicit dead run state produces `PlayerDied`; starvation takes precedence over exit. Run lifecycle and persistence remain the caller's responsibility; presentation retains its own input gate while replaying results.

The following chronological traces are verified by [TurnControllerTests](../Assets/Tests/EditMode/TurnControllerTests.cs); phase markers are test fixtures, not production events. They follow [GameDesignContract section 10.2](GameDesignContract.md#102-kolejność-faz) and resolved O-002 (2026-09-27): rewards precede cost, then starvation prevents completion of an exit reached by the same action.

| Example | Chronological trace | Outcome |
| --- | --- | --- |
| Accepted move, Food 5 | validate -> `EntityMoved` -> `ActionCostApplied` (Food 4) -> terminal check -> locked intents -> environment -> terminal check -> next intents -> unlock | One accepted turn; one cost. |
| Blocked move | validate -> rejected `Blocked` -> unlock | No events, turn, resource cost, or later phases; board and run unchanged. |
| Exit and starvation, Food 1 | validate -> `EntityMoved` -> `ActionCostApplied` (Food 0) -> `PlayerStarved` -> unlock | Board terminal; no `ExitReached`, enemies, environment, or planning. |
| Food reward 2 on exit, Food 1 | validate -> `EntityMoved` -> `ItemCollected` -> `FoodRestored` (Food 3) -> `ActionCostApplied` (Food 2) -> `ExitReached` -> unlock | Live exit; no later phases. |
| Health death during locked intents or environment | validate -> `EntityWaited` -> `ActionCostApplied` -> first terminal check -> locked intents -> environment -> second terminal check -> `PlayerDied` -> unlock | Board terminal; next-intent planning skipped. |

Validation observed on Unity 6000.3.21f1: **48/48 EditMode tests passed** (25 `TurnControllerTests`, 14 `MovementResolverTests`, 9 `TurnContractsTests`; no failures or skips). Command: `unity test . --mode EditMode --filter "HallowBlaze.Tests.EditMode.TurnControllerTests;HallowBlaze.Tests.EditMode.MovementResolverTests;HallowBlaze.Tests.EditMode.TurnContractsTests" --output "Temp/TestResults/M3.5-EditMode.xml" --timeout 240 -- -nographics`. Independent local review: **PASS**. Baseline: branch `M3/TurnController`, commit `aec6486360cf6e8b789ac1b02fefe2ad0247079a`. Input/presentation integration remains M3.6; AI, weather, inventory, and save schema changes are outside this card.

---

## `M3.6` — Runtime input-to-presentation integration (tracking umbrella)

**Status:** `Done` — all three children independently accepted; M3.6.3 closeout accepted 2026-10-08 after Reviewer `PASS`.
**Priority:** P0
**Related contract:** sections 10.2, 18, and 21.1/21.2/21.5; resolved O-004.

**Rationale:** The view must reproduce a resolved result rather than decide rules again. This migration closes the paths to duplicate movement, duplicate resource cost, trigger-owned outcomes, and competing coroutines, while leaving one reusable seam for later enemy, interaction, route-leg, and inventory commands.

**Current behavior:** `BoardManager` instantiates a legacy board made of Unity objects but does not publish the authoritative `BoardState`, player `EntityId`, `TurnController`, and entity-to-view registry required by the accepted turn core. `PlayerScript`, `MovingObject`, `GameManager`, triggers, physics queries, UI, and coroutines still share input, rule mutation, turn scheduling, and presentation responsibilities.

**Expected outcome:** The production path is:

```text
PC input
→ complete PlayerCommand
→ TurnController.Resolve exactly once
→ TurnResult + ordered GameEvent[]
→ sequential Presentation replay from authoritative state
→ input unlock
```

The migration is deliberately split because command submission cannot safely precede an authoritative runtime, while production cutover cannot be reviewed safely in the same iteration that invents the reusable presenter. `M3.6.1`, `M3.6.2`, and `M3.6.3` run in order with a separate writer and independent review for each child.

| Child | Delivers | Proves | Explicitly leaves for the next child |
| --- | --- | --- | --- |
| `M3.6.1` | one authoritative runtime and entity-to-view map | the generated board and domain start synchronized | input submission and event replay |
| `M3.6.2` | reusable command/gate/presenter pipeline | single resolution, ordered replay, and safe failure recovery in isolation | replacement of legacy production callbacks |
| `M3.6.3` | production cutover | one live gameplay authority under rapid input, lifecycle gates, reload, and terminal outcomes | enemy AI and later interaction/tool/inventory rules |

**Umbrella scope:** Establish the board runtime boundary, implement reusable command submission/event replay, then replace the legacy production path and prove the complete PC loop.

**Umbrella non-goals:** No enemy AI, target-selection rules, tool or inventory flow, model-first generator, final HUD, multi-platform input, new gameplay rules, or save schema. Those remain with `M3.7+`, `M4`, `M5`, and deferred `M10`.

**Dependencies:** `M3.5`, the accepted M2 board-request/outcome boundary, and resolved O-004 selecting PC as the reference platform.

**Completion evidence:** All three children are `Done`; their handoffs compose one ownership diagram and leave no second gameplay-mutation path. Later dependencies on `M3.6` mean this complete umbrella, not an individual child.

**Save and compatibility impact:** No schema change. Gameplay state remains in domain/session owners; input focus, animation progress, presenter queues, and view registries are never persisted.

---

## `M3.6.1` — Legacy board-to-domain runtime composition

**Status:** `Done` — accepted 2026-10-04 after independent Reviewer `PASS`.
**Priority:** P0
**Related contract:** sections 9, 10.2, and 21.1/21.2/21.5.

**Rationale:** `TurnController` cannot own a live turn until the generated scene and the domain describe the same board. Making this boundary explicit first prevents the input adapter from reconstructing legality from colliders or creating a second partial model.

**Current behavior:** `BoardManager.SetupScene` instantiates floor, exit, obstacles, resources, enemies, and other legacy views directly. The active board request is stable, but there is no published runtime containing `BoardState`, a player ID, one controller, and a read-only view lookup. Unsupported trigger content can still mutate `RunState` outside the resolver.

**Expected outcome:** Every successful board startup atomically publishes exactly one runtime containing the authoritative `BoardState`, the board-local player `EntityId`, one `TurnController`, and a read-only `EntityId → Unity view` registry. The legacy generator may choose the initial layout, but after bootstrap `BoardState` alone answers gameplay queries.

**Scope:** Add a Unity-facing composition/import boundary for the current generated layout; allocate stable board-local IDs for the lifetime of that board; create the controller and view registry; classify every current prefab/content category as `mapped gameplay entity`, `presentation-only`, or `intentionally disabled`; expose lifecycle/disposal and startup diagnostics. Composition itself performs no gameplay mutation. The handoff identifies every unsupported pickup/trigger path that `M3.6.3` must detach during production cutover.

**Non-goals:** No player input submission, event replay, movement animation, enemy planning/execution, target-interaction semantics, model-first generation, content rebalance, or persistence. No scene or prefab change is authorized by default; any later serialized change requires its own exact allowlist.

**Dependencies:** `M3.5` and `M2.7`.

**Allowed file area:** Board runtime/composition adapters under Presentation or Session, the minimum `BoardManager`/`GameManager` composition seam, and focused EditMode/PlayMode tests. Core Board/Turns changes are limited to read-only access required by composition and may not change rules. Scenes, prefabs, packages, and `ProjectSettings` are excluded unless a later child allowlist names an exact asset.

**Acceptance criteria:**

- one successful `BoardRequest` produces one complete runtime and never publishes a partial runtime;
- the runtime references the active run, one authoritative board, one player ID, and one controller;
- every collision-relevant or event-addressable current view is mapped or explicitly disabled, and every remaining visual is documented as presentation-only;
- the registry is read-only, IDs remain stable for the board lifetime, and domain objects contain no Unity references;
- model positions and initial view positions agree for every mapped entity;
- a reload disposes the old runtime and creates a new registry/controller without leaking IDs or views;
- unknown/duplicate/out-of-bounds content fails startup with a reproducible diagnostic and keeps gameplay input blocked;
- composing and publishing the runtime does not mutate `RunState`, and every legacy pickup/trigger mutation path still awaiting `M3.6.3` is enumerated rather than hidden.

**Test plan:** EditMode mapping fixtures for every classification, duplicate IDs/positions, bounds, missing player/terrain/exit, and unsupported content; PlayMode startup for representative generated boards, model/view parity, failed-start input blocking, reload isolation, and runtime disposal. No gameplay command is submitted in this child.

**Save and compatibility impact:** None. The runtime is reconstructed from the between-board checkpoint and deterministic board inputs; entity-view bindings and partially presented state are not saved.

**Required handoff:** Runtime ownership/lifetime diagram, complete current-content classification table, `BoardRequest → runtime` field map, failure matrix, and proof that no Unity object entered the domain graph.

**Implementation handoff (accepted 2026-10-04):**

Runtime ownership and lifetime:

```text
GameManager
├─ borrows the active RunState owned by the session
├─ publishes ActiveBoardRequest and ActiveBoardRuntime together after SetupScene succeeds
└─ disposes the runtime on failure, non-gameplay scene load, run restart/abandon, or destruction
   └─ BoardRuntime
      ├─ references the same active RunState without mutating it
      ├─ owns the authoritative BoardState and one TurnController
      ├─ owns the board-local PlayerId
      └─ owns a read-only EntityId -> GameObject presentation registry

BoardManager
├─ generates all views under one inactive staging root
├─ composes and validates the complete runtime before publication
├─ activates and publishes the staging root only after composition succeeds
└─ on failure/reload, disposes the runtime and destroys the generated root
```

The player view remains scene-owned; generated board views are owned by the active `BoardManager` root. Disposal clears the registry and releases runtime references. A reload creates a fresh root, registry, ID set, and controller; IDs are stable only for the lifetime of that board and never derive from Unity `InstanceID` or descriptor enumeration order.

Current-content classification:

| Legacy category | Classification | Domain mapping / note |
| --- | --- | --- |
| `Player` | mapped gameplay entity | `Actor`, `Player`, `legacy.player` |
| `Floor` | mapped gameplay entity | walkable `Terrain`, `legacy.floor`; every in-bounds cell is required |
| `OuterWall` | presentation-only | decorative boundary outside authoritative board bounds |
| `Wall` | mapped gameplay entity | `Obstacle`, `legacy.wall` |
| `Exit` | mapped gameplay entity | `Item`, `legacy.exit`, `IsExit` |
| `Food` | mapped gameplay entity | `Item`, `legacy.food`, automatic Food reward `10` |
| `Soda` | mapped gameplay entity | `Item`, `legacy.soda`, automatic Food reward `20` |
| `BushFood` | mapped gameplay entity | `Item`, `legacy.bush-food`, automatic Food reward `10` |
| `BuriedFood` | mapped gameplay entity | interactable `Item`, `legacy.buried-food` |
| `Aid` | mapped gameplay entity | interactable `Item`, `legacy.aid`; final effect remains deferred |
| `Enemy` | mapped gameplay entity | `Actor`, `Enemy`, `legacy.enemy`; execution remains deferred |

No currently generated known category is intentionally disabled. The classification exists as an explicit safe state for future known content; an unknown category is a startup error rather than an implicit fallback.

`BoardRequest → runtime` field map:

| Request field | Composition/runtime use |
| --- | --- |
| `RunId` | must equal the active `RunState.RunId`; retained through `BoardRuntime.Request` |
| `RunSeed` | must equal `RunState.RunSeed`; retained for deterministic board identity |
| `WorldNodeId` | must equal `RunState.WorldNodeId`; retained as board boundary identity |
| `CurrentDay` | must equal `RunState.CurrentDay`; retained as board boundary identity |
| `BoardSeed` | must equal `RunState.GetBoardSeed()`; drives the legacy generator before composition |
| `PlaceKind` | retained in the request for the generation/content boundary |
| `BiomeFamily` | retained in the request for the generation/content boundary |
| `LegacyDifficultyLevel` | supplied to legacy board generation; it does not mutate the run during composition |

Generated grid width/height become `GridBounds`; the complete descriptor set becomes `BoardState` plus the presentation registry. Mapped descriptors are sorted by layer, grid position, content ID, and kind before sequential board-local IDs are assigned.

Failure matrix:

| Invalid condition | Stable diagnostic | Publication/lifecycle result |
| --- | --- | --- |
| null request, run, layout, descriptor, or view; inactive/mismatched run identity | `InvalidInput` | no runtime/request publication; staging root destroyed; gameplay input remains blocked |
| category absent from the explicit catalog | `UnknownContent` | same atomic failure behavior |
| repeated Unity view or repeated gameplay layer/cell | `DuplicateEntity` | same atomic failure behavior |
| mapped content outside declared bounds | `OutOfBounds` | same atomic failure behavior |
| descriptor grid position differs from the Unity view position | `ViewPositionMismatch` | same atomic failure behavior |
| player count is not exactly one | `MissingPlayer` | same atomic failure behavior |
| no mapped exit exists | `MissingExit` | same atomic failure behavior |
| any in-bounds cell lacks mapped terrain | `MissingTerrain` | same atomic failure behavior |

Domain-isolation evidence: the Unity references exist only in `LegacyBoardView` and the presentation-owned runtime registry. `BoardState`, `BoardEntityState`, and `BoardEntityDefinition` receive only domain primitives, stable textual content IDs, traits, and integer rewards. `BoardRuntimeCompositionTests.Compose_DoesNotMutateRunStateAndKeepsUnityOutOfDomainTypes` verifies that composition leaves the supplied `RunState` snapshot unchanged and reflects over the owning domain types to reject direct `UnityEngine.Object` fields. The runtime registry is exposed through `IReadOnlyDictionary<EntityId, GameObject>` and is emptied on disposal.

Legacy mutation paths intentionally deferred to the `M3.6.3` production cutover:

- `PlayerScript.AttemptMove`: movement and Food cost;
- `PlayerScript.OnTriggerEnter2D`: Exit/Food/Soda/Aid pickup and outcome mutations;
- `PlayerScript.AttemptGathering`: Carrot pickup and Food cost;
- `PlayerScript.OnCantMove`: wall damage;
- `GameManager.Update` / `MoveEnemies`: enemy scheduling;
- `Enemy.MoveEnemy` / `OnCantMove`: enemy movement, attack, and player health loss.

Validation evidence: Unity 6000.3.21f1 compiled the changed assemblies; focused EditMode coverage (`BoardRuntimeCompositionTests` plus `TurnControllerTests`) passed `36/36`; focused PlayMode coverage (`BoardRuntimeStartupTests` plus `GameSessionLifecycleTests`) passed `21/21`; editor Problems reported no errors; `git diff --check` passed. The accepted implementation baseline was branch `M3/RuntimeInputToPresentation` at `7083228c8889399299a2ad8cf957e0cd6cf9bcd8`. Independent `qwen-reviewer` verdict: `PASS`. At M3.6.1 acceptance, `M3.6.2` was the next executable child; the M3.6 umbrella remains `Planned` until all three children are accepted.

---

## `M3.6.2` — Command submission and ordered event presentation

**Status:** `Done` — Lead implementation accepted 2026-10-07 after mechanical validation and independent Reviewer `PASS`.
**Priority:** P0
**Related contract:** sections 10.1/10.2, 18, and 21.2.

**Rationale:** Input locking and ordered replay are reusable presentation concerns. Proving them against the runtime in isolation makes rapid-submit, zero-duration animation, failure recovery, and future command extension testable before legacy production callbacks are removed.

**Current behavior:** No Unity adapter submits a complete `PlayerCommand` to the active `TurnController`, and no presenter owns the ordered `GameEvent` queue. Existing movement/resource/outcome feedback is coupled to the methods that mutate state.

**Expected outcome:** An extensible command-source seam translates the current PC controls into complete commands without enumerating every future concrete command in one closed switch. The reference binding provides cardinal `MoveCommand` and an explicit `WaitCommand`; target interaction remains unbound until `M5.1` can expose an unambiguous target query. Every admitted submission invokes `Resolve` exactly once, then one presenter replays the returned result while its own input gate remains closed.

**Scope:** Implement the reusable command-submission coordinator, presentation gate, ordered dispatcher/handler registry, zero-duration animation mode, authoritative HUD refresh, rejection feedback, terminal-outcome sink abstraction, explicit unknown-event policy, and isolated test views/sinks. A future modal may build or cancel a draft for free, but it may submit only one complete command and never create a partial turn.

**Non-goals:** No production `PlayerScript`/`GameManager` cutover, enemy AI, target picker, wall-damage rule, final input remapping UI, final HUD/art, mobile controls, scene/prefab edit, or new command/event type.

**Dependencies:** `M3.6.1`.

**Allowed file area:** Presentation Input/Turns/HUD adapters and focused EditMode/PlayMode tests. Existing production input and lifecycle scripts remain unchanged until `M3.6.3`; scenes and prefabs are excluded.

**Acceptance criteria:**

- each admitted command calls the active controller once; submissions while setup, modal, resolution, or presentation is blocked call it zero times;
- a rejected result presents its stable reason, changes no view/domain resource, and releases the presentation gate;
- accepted events are awaited in resolver order, with no parallel handler or second resolver;
- `EntityMoved` animates or immediately snaps the registered view and verifies the authoritative position;
- `EntityWaited` and `InteractionPerformed` produce feedback only; `ItemCollected` removes/hides the registered item view; `FoodRestored` and `ActionCostApplied` refresh the HUD from `RunState` rather than applying their amounts again;
- `ExitReached`, `PlayerStarved`, and `PlayerDied` notify an injected guarded outcome sink only at their ordered replay position; production binding remains for `M3.6.3`;
- animations enabled and disabled use the same handlers and produce identical final transforms, visibility, HUD, outcome, and input-gate state;
- an unknown event is never ignored: it produces a testable diagnostic, aborts the remaining visual replay, resynchronizes registered views/HUD from authoritative state, and releases the gate without resolving again;
- completion, rejection, cancellation before submit, and controlled presentation failure cannot leave input permanently locked.

**Test plan:** EditMode coordinator/dispatcher tests for single dispatch, result order, rejection, all current event types, unknown event, and exception-safe gate release; isolated PlayMode fake-view tests for rapid repeated input, animation on/off parity, item removal, HUD refresh, terminal sink ordering, and disabled-input states.

**Save and compatibility impact:** None. Only the already-resolved domain state crosses existing save boundaries; input focus, queues, animation progress, and modal drafts remain transient.

**Required handoff:** Command-source extension diagram, event-to-handler responsibility table, gate state machine, enabled/disabled animation trace, unknown-event recovery trace, and exact single-submit evidence.

**Implementation handoff (accepted 2026-10-07):**

Command-source extension and ownership:

```text
PC arrows/WASD -> MoveCommand factory
PC Space       -> WaitCommand factory
future binding -> complete-command factory (PcCommandSource.Bind)
future modal   -> ICommandSource.TryTakeCommand / CancelDraft
                         |
                         v
CommandPresentationCoordinator (one main-thread owner per BoardRuntime)
   -> PresentationGate admission
   -> runtime.Controller.Resolve exactly once
   -> immutable TurnResult
   -> OrderedEventDispatcher exact-type registry, one awaited event at a time
   -> BoardEventPresenter registered views / IRunHud / ITurnFeedback / IBoardOutcomeSink
   -> finally: release submission ownership, preserve external blocks
```

`PcCommandSource` samples key-down edges at most once per frame. No command is buffered; absent or ambiguous chords produce no command. A blocked coordinator does not sample the source. `CancelDraft` is free and never resolves a partial intent. `Bind` adds complete-command factories without switching over concrete future commands. Target interaction is intentionally unbound; tests may submit an already-complete `InteractCommand` directly.

Event responsibilities:

| Existing domain event | Ordered handler responsibility | Forbidden side effect |
| --- | --- | --- |
| `EntityMoved` | interpolate or snap the registered view, preserve its Z, verify the authoritative destination | no occupancy mutation or physics legality query |
| `EntityWaited` | `ITurnFeedback.ShowEvent` | no move or resource mutation |
| `InteractionPerformed` | `ITurnFeedback.ShowEvent` | no interaction rule or target picker |
| `ItemCollected` | verify removal from `BoardState`, hide the registered view | no second collection/reward |
| `FoodRestored` | refresh HUD with current `RunState.Health/Food` | never apply `Amount` again |
| `ActionCostApplied` | refresh HUD with current `RunState.Health/Food` | never apply `CostAmount` again |
| `ExitReached` | `IBoardOutcomeSink.TryNotify(runtime.Request, event)` at this replay index | no production lifecycle binding in this child |
| `PlayerStarved` | same guarded outcome sink at this replay index | no second starvation rule or persistence |
| `PlayerDied` | same guarded outcome sink at this replay index | no second damage/death rule or persistence |

The injected outcome owner must reject stale/duplicate requests without effects. Isolated PlayMode sinks prove that guard and ordered delivery. Production `BoardOutcome` composition remains in M3.6.3; controlled exit/death event fixtures do not introduce new domain rules.

Gate state machine:

```text
Idle + Setup/Modal/Disabled block -> no admission, zero controller calls
Idle + no external blocks       -> Resolving (gate acquired before sampling)
Resolving + canceled/no command -> Idle, zero controller calls
Resolving + domain rejection   -> stable rejection feedback -> Idle
Resolving + accepted result    -> Presenting
Presenting + any new submit    -> blocked, zero additional controller calls
Presenting + completion/fault/cancellation -> Idle in finally
```

Setup starts blocked and its owner releases it only after synchronization. External blocks are independent flags and are rechecked after command sampling; completing a turn cannot clear a modal/setup/disabled block. Disposed coordinators/runtimes and terminal/resolving controllers also prevent admission. The lifecycle owner disposes the coordinator before replacing the runtime. Disposal requests cooperative cancellation; handlers must finish/stop before their completion task returns.

Animation trace for a Move onto automatic Food, starting at Food 100:

```text
Resolve once: move -> remove item -> reward 10 -> cost 1; authoritative Food = 109
enabled:  await movement frames -> hide item -> HUD(100,109) -> HUD(100,109) -> gate Idle
disabled: snap in same handler -> hide item -> HUD(100,109) -> HUD(100,109) -> gate Idle
```

Both traces finish with the same player transform, hidden item, unchanged domain result and HUD. Full controlled terminal sequences additionally prove that Exit/Starvation/Death notification comes after movement, removal and HUD refresh in both modes. A real starvation result blocks later input through the terminal controller even after the presentation gate returns to Idle.

Unknown-event/failure recovery trace:

```text
already-resolved result -> awaited known events -> unknown exact event type at index N
   -> diagnostic(Code, EventIndex, EventType)
   -> abort all remaining visual events, including later terminal notifications
   -> snap/activate existing registered entities; hide removed ones; refresh authoritative HUD
   -> release submission ownership; do not call Resolve again or roll back the accepted turn
```

Handler exceptions and replay cancellation use the same recovery path. Diagnostic and recovery callback faults are recorded as secondary errors, not allowed to strand the gate. Recovery attempts every registered view and the HUD independently; missing/destroyed views are explicit errors rather than silently successful recovery. Source/rejection callback exceptions propagate with the gate still released; they do not replay or mutate rejected domain state.

Single-submit evidence: `PendingHandler_BlocksRapidSubmissionsAndPreservesModalOwner` holds the first movement handler unfinished, rejects ten repeat submissions, and asserts `ResolutionCount == 1`, Food 99, no cost handler before movement completion, ordered replay afterward, and preservation of the modal block. PlayMode repeats twenty inputs during a real animation and verifies one resolution and Food 109 after exactly one pickup/reward/cost.

Validation: baseline `M3/OrderedEventPresentation` at `36bfbdd145fb0e9350d849c3e64f7ebaea81e015`; Unity 6000.3.21f1 compiled the implementation; focused `CommandPresentationPipelineTests` passed `30/30` EditMode and `OrderedBoardPresentationTests` passed `14/14` PlayMode. Reports/logs were written outside the project and fresh XML identities/counts/results were inspected. Editor Problems and `git diff --check` passed. Independent `qwen-reviewer` verdict: `PASS`. Only new presentation/test sources, Unity-generated matching metadata, two required assembly references, and this Lead-owned handoff changed. Core rules, production scripts, scenes, prefabs, packages, settings and save schemas are unchanged. M3.6.3 is the next executable child; the M3.6 umbrella remains `Planned` until production cutover is independently accepted.

---

## `M3.6.3` — Production cutover and PlayMode acceptance gate

**Status:** `Done` — accepted 2026-10-08 after final independent Reviewer `PASS`; owner-confirmed manual PC smoke resolves the previous evidence blocker.
**Priority:** P0
**Related contract:** sections 10, 18, and 21.1/21.2/21.5; `M0.8` regression contract.

**Rationale:** The reusable path is valuable only when the scene has exactly one gameplay authority. A separate cutover makes removal of legacy linecast, trigger, direct-resource, and coroutine paths reviewable and prevents a temporary dual system from becoming permanent.

**Behavior at ticket entry:** `PlayerScript` read input and mutated resources/outcomes, `MovingObject` used `Physics2D.Linecast` to decide movement, trigger callbacks collected resources and reached exits, and `GameManager` scheduled turns with `playerTurn`, `EndPlayerTurn`, and `MoveEnemies` coroutines. The implementation described below removes these paths.

**Expected outcome:** Production PC gameplay routes every supported board action through the `M3.6.2` coordinator and the one controller created by `M3.6.1`. `PlayerScript` becomes an input/view adapter, `MovingObject` is animation-only or removed, and `GameManager` composes the runtime plus guarded board outcomes without deciding turn legality. The existing art and supported feedback remain, but physics, transforms, triggers, and coroutines no longer mutate or adjudicate gameplay.

**Scope:** Bind PC movement/Wait to the command source; connect registered production views, HUD, sounds, and guarded `BoardOutcome`; remove or disable legacy player movement, pickup, cost, death/exit, and turn-scheduling paths; update the relevant M0.8 reflection tests to the new public behavior; document the intentionally deferred legacy content behavior.

**Non-goals:** No domain enemy AI or enemy damage, target-selection UI, bare-hand wall rule, tool behavior, aid/unsupported-pickup rule, generator rewrite, final HUD/art, mobile input, save migration, or future M5/M10 interaction. Legacy enemy views remain logically inert until `M3.7`/`M3.8`; they must not continue through a hidden coroutine path.

**Dependencies:** `M3.6.2` and the accepted guarded `BoardOutcome` lifecycle from M2.

**Allowed file area:** `PlayerScript.cs`, `MovingObject.cs`, `GameManager.cs`, the M3.6 Presentation/runtime adapters, strictly required legacy input/UI helpers, and focused EditMode/PlayMode tests. `BoardManager.cs` may change only if the accepted `M3.6.1` composition seam requires final wiring. `Enemy.cs` may only be detached from legacy scheduling, not given new AI. Any scene/prefab change requires a separately declared exact allowlist and reference validation.

**Acceptance criteria:**

- one admitted PC input produces one command, one controller call, one accepted turn result, at most one player move, one action cost, and one matching presentation/audio sequence;
- blocked/out-of-bounds/invalid input is cost-free, does not move the view, and does not damage a legacy wall or start an enemy/environment phase;
- `Physics2D.Linecast`, collider/trigger order, and `Transform` never decide movement, pickup, resource cost, death, or exit legality;
- legacy trigger pickup/exit and direct `RunState` cost/reward paths cannot fire alongside event replay;
- `EndPlayerTurn`, `playerTurn`, and legacy `MoveEnemies` no longer schedule consequences of player commands; legacy enemies are visibly classified as inert until their domain cards;
- the presentation gate composes correctly with setup, pause, route-choice, terminal, and reload blocking and rejects rapid duplicate input;
- each terminal result reaches the guarded active `BoardOutcome` path exactly once after preceding events are presented; stale/duplicate outcomes remain rejected;
- animation enabled/disabled and scene reload produce the same authoritative board/run result and synchronized view/HUD;
- the rebaselined `M0.8` regression proves input → one `Resolve`, one accepted move/cost/sound, a free blocked attempt with no wall damage, and one exit outcome;
- no production gameplay mutation source remains outside the documented domain/controller path.

**Test plan:** Focused EditMode tests for production command mapping and retired-method/source assertions where practical; PlayMode rapid input, free rejection, accepted movement/Wait, automatic supported pickup, resource/HUD order, pause/setup/route gates, animations on/off, death/exit/stale outcome, reload isolation, and rebaselined M0.8 regression; then the full relevant PlayMode regression and manual PC smoke across free tile, obstacle, supported resource, Wait, exit, pause, route choice, death, and reload.

**Save and compatibility impact:** No schema change. Existing between-board lifecycle persists only completed domain outcomes. Mid-animation, queued input, presentation failure, view registry, and intentionally disabled legacy content state are not saved.

**Required handoff:** Final Input → Command → Result → Events → View diagram, removed/disabled source-of-truth inventory with code-search evidence, current-content/deferred-behavior table, input/gate map, exact automated and manual results, and proof that terminal outcomes and resource costs occur once.

### M3.6.3 implementation handoff (2026-10-07)

The Lead implemented this candidate directly after the owner explicitly authorized discarding the failed local-worker attempt. The recovery baseline is branch `M3/ProductionCutover`, commit `af030818d5de705968e26907139c435bc26ecd86`, Git root `D:/Repos/HallowBlaze`, Unity project `D:/Repos/HallowBlaze/HallowBlaze`. No commit or branch was created by the agent.

```mermaid
flowchart LR
   PC[PC key-down] --> Source[PcCommandSource: Move or Wait]
   Source --> View[Active PlayerScript adapter]
   View --> Admission[GameManager lifecycle admission]
   Admission --> Coordinator[One CommandPresentationCoordinator]
   Coordinator --> Controller[One BoardRuntime TurnController]
   Controller --> Result[TurnResult: state already resolved]
   Result --> Events[Ordered GameEvents]
   Events --> Presenter[BoardEventPresenter]
   Presenter --> Output[Registered views, authoritative HUD, audio]
   Presenter --> Outcome[Guarded active BoardOutcome]
   Outcome --> Lifecycle[Route choice or run completion]
```

`BoardState` and `RunState` decide legality, supported rewards, action cost, and terminal results. Presentation does not apply amounts again. The composer marks the terrain under a legacy Exit descriptor as walkable exit terrain, retaining stable IDs, content IDs, and its registered Exit item/view. This repairs the import boundary to the existing resolver's terrain-based exit rule without changing Core rules.

The active player view is checked against the runtime registry before it can submit. The manager owns one presenter per board and disposes it before disposing the runtime. Replaced-board replay is canceled; the ordered outcome sink requires the exact current request instance, not merely the same logical board identity. Terminal run abandonment does not dispose the presenter from inside its own death callback.

#### Retired mutation sources

| Previous source | Cutover state |
| --- | --- |
| `PlayerScript.AttemptMove`, axis/touch polling and direct Food cost | Removed; PC key-down produces complete commands only |
| `MovingObject.Move`, `SmoothMovement`, `AttemptMove`, `OnCantMove`, `Physics2D.Linecast` | Removed; the base component retains serialized animation/layer compatibility fields only |
| Player pickup/exit trigger callbacks, `AttemptGathering`, `OnCantMove`, wall damage | Removed; no parallel pickup, exit, wall-attack, or unsupported interaction path |
| `PlayerScript.LoseHealth`, `CheckIfGameOver`, resource-delta subscriptions | Removed; HUD/feedback read authoritative state and terminal events |
| `GameManager.Update`, `playerTurn`, `EndPlayerTurn`, `MoveEnemies`, enemy coroutine state | Removed; no legacy consequence scheduling |
| `Enemy` registration, movement, cadence and attack callbacks | Removed; serialized art/audio tuning remains, with no AI or damage authority |
| `LegacyBoardContentCatalog.DeferredLegacyMutationPaths` | Preserved public API, now an empty inventory of connected legacy mutation paths |

Code-search evidence: `Assets/Scripts/{GameManager,PlayerScript,MovingObject,Enemy}.cs` has no matches for `Physics2D\.Linecast|OnTriggerEnter2D|OnTriggerExit2D|AttemptMove|AttemptGathering|OnCantMove|EndPlayerTurn|MoveEnemies|MoveEnemy|playerTurn|enemiesMoving|ConsumeFood|RestoreFood|TakeDamage|TryMove|TryRemove|Input\.GetAxis`. The rebaselined M0.8 test additionally asserts absence of retired methods. Transforms are outputs of composition/presentation, not runtime legality checks.

#### Current content and deferred behavior

| Content | Production behavior after cutover | Deferred behavior |
| --- | --- | --- |
| Player | Cardinal Move and Wait through the single controller | Mobile input and future interaction bindings |
| Floor | Authoritative walkable terrain | None in this card |
| OuterWall | Presentation-only perimeter art | No separate gameplay mutation |
| Wall | Domain obstacle; blocked movement is free and does not damage it | Bare-hand/tool interaction rules |
| Exit | Existing terrain exit rule; one ordered guarded route-choice outcome | Future route-segment identity work |
| Food / Soda / BushFood | Existing automatic rewards 10 / 20 / 10, then one action cost; item view hidden by replay | No trigger-based alternative |
| BuriedFood / Aid | Mapped content without a supported PC interaction; no trigger reward/healing | Later accepted interaction/tool/aid rules |
| Enemy | Inert registered actor occupying and blocking its domain cell | Domain AI and damage in M3.7/M3.8 |

Food/Soda feedback uses the registered collected view only to choose an audio cue; tags do not decide rewards. Missing audio clips/managers are skipped without introducing gameplay effects. Existing prefabs, scenes and serialized tuning references are unchanged.

#### Input and gate map

| Owner or input | Behavior |
| --- | --- |
| Arrow keys / WASD | One cardinal `MoveCommand` per unambiguous key-down frame |
| Space | One `WaitCommand` |
| No key / ambiguous chord | No command; no Resolve or cost; no buffering |
| Setup / board startup | Setup block; source is not sampled and controller is not called |
| Resolving / presenting | Coordinator rejects duplicate submissions until ordered replay completes |
| Pause / settings | Pause's Modal block remains even if unscaled replay completes or intro ends |
| Route choice | Independent Modal ownership; releasing pause or a late intro callback cannot reopen input |
| Resume | Input remains blocked in the release frame; eligible on the next frame |
| Terminal / disabled manager / requested reload | Disabled ownership prevents further admission |
| Stale, disabled or inactive player view | Adapter rejects before manager/controller submission |
| Replaced runtime | Presenter/coordinator disposal cancels old replay and rejects old outcomes |

Starting another run discards the previous `WorldMapService` choice-state cache. Reload creates a fresh runtime/controller and resynchronizes player view and HUD from the active run. No presentation queue or mid-animation state is persisted.

#### Validation and once-only evidence

Unity version: `6000.3.21f1`; Unity Test Framework: `1.6.0`. Tests use isolated temporary persistence roots. Reports/logs are outside the project; the Lead checked fresh XML identities, nonzero execution counts, `Passed`, zero failures and zero skipped tests.

```powershell
unity test "D:\Repos\HallowBlaze\HallowBlaze" --mode PlayMode --output "$env:TEMP\HB-M363-lead-full-playmode-20261007.xml" -- -nographics -logFile "$env:TEMP\HB-M363-lead-full-playmode-20261007.log"
unity test "D:\Repos\HallowBlaze\HallowBlaze" --mode EditMode --filter "HallowBlaze.Tests.EditMode.BoardRuntimeCompositionTests;HallowBlaze.Tests.EditMode.CommandPresentationPipelineTests" --output "$env:TEMP\HB-M363-lead-focused-editmode-20261007.xml" -- -nographics -logFile "$env:TEMP\HB-M363-lead-focused-editmode-20261007.log"
```

| Final automated gate | Passed / total | Failed / skipped |
| --- | --- | --- |
| Full `HallowBlaze.Tests.PlayMode` assembly | 66 / 66 | 0 / 0 |
| `BoardRuntimeCompositionTests` | 12 / 12 | 0 / 0 |
| `CommandPresentationPipelineTests` | 30 / 30 | 0 / 0 |
| Changed-file editor diagnostics | No errors | Not a substitute for Unity compilation |
| `git diff --check` | Passed | Only existing LF/CRLF normalization warnings |

Full PlayMode includes infrastructure/M0.8 (12), ordered presentation (14), pause (11), lifecycle (18), startup (4), atlas (1), ownership/persistence (3), atlas persistence (1), persistence path (1), and offline records (1).

`PlayerMoveResolvesOnce` admits injected PC input, blocks twenty rapid duplicate submissions during animation, and observes exactly one Resolve, one move, one Food cost and one movement sound. Rejected wall/out-of-bounds attempts preserve Food, wall health and view/audio state; invalid Direction is rejected before submission. Space costs once without movement. Supported Food rewards occur before cost, with HUD and item view changes only at their ordered replay positions. Soda pickup has the same authoritative result, final HUD and two audio cues with animation on or off.

`EnteringExitSnapsOnceCostsOnceAndGuardsOneOutcome` uses legal commands, checks the final view before route notification, costs once per move and rejects duplicate outcomes. Main-scene route lifecycle tests now traverse a legal path using injected PC key bindings rather than synthesizing Exit events. Starvation is produced by a real Wait at Food 1; health death remains an explicit existing-event fixture and does not invent an enemy-damage rule.

Reload-mid-animation proves old replay cancellation/disposal, zero resolutions in the replacement controller, preserved already-resolved resources, and rejection of an old request even when both boards have the same logical identity. Setup completion, pause/resume, route ownership, terminal admission and replacement-view isolation are covered by PlayMode and coordinator tests.

Manual PC smoke: **Passed, confirmed by the owner on 2026-10-08 for the manual session on 2026-10-07**. The owner confirmed that the manually tested behavior matched expectations, completing the agreed PC smoke gate. This is owner-reported acceptance, not an agent-run manual test or a claim based on automated input. Inert enemies and deferred BuriedFood/Aid interaction are accepted non-goals, not smoke failures. The earlier Editor connection blocker was resolved by opening the active D: project; CLI then confirmed a reachable Pipeline server. No legacy Unity integration or package upgrade was used.

Closeout display adjustment: at the owner's request, the `Day` label uses `CurrentDay + 1`. Internal day, completed-day score, board identity and save values remain unchanged. Automated tests were not rerun for this one-line display adjustment, as explicitly requested; the test results above belong to the production cutover validation on 2026-10-07.

Initial independent read-only `qwen-reviewer` verdict: **BLOCKED**, solely for missing manual PC smoke evidence, with no material semantic code defect reported after inspecting terminal handling, stale requests, runtime replacement, presentation, gates and stale input. Final independent closeout review on 2026-10-08: **PASS**; the owner's confirmation supplies the missing smoke evidence and the Lead accepts M3.6.3. The automated results above remain the 2026-10-07 evidence and were not rerun for this closeout. Scope is thirteen code/test files plus this Lead-owned handoff; Core, BoardManager, scenes, prefabs, `.meta` files, packages, settings, save schemas and protected agent configuration remain unchanged.

---

## `M3.7` - Pure Shambler model and locked intent (tracking umbrella)

**Status:** `Done` - all eleven children independently accepted by 2026-10-09. Deterministic pursuit, alternating cadence, locked movement/attacks, declared player-entry hits, and isolated controller phases are validated. Production composition and intent visibility remain outside this umbrella.
**Priority:** P0
**Related contract:** sections 10.2, 11.1, and the accepted owner decision in 11.3.1.

**Rationale:** A predictable enemy is part of the puzzle. Planning, retaining a plan, and executing it are separate contracts. Fixed-cell attacks and the declared attack-on-entry condition must preserve the announced target rather than select a hidden replacement action.

**Current behavior:** The M3.6.3 production candidate leaves enemy actors inert in the authoritative grid. `TurnController` already exposes phase 5 (`ExecuteLockedIntents`) and phase 8 (`PlanNextIntents`) through `TurnPhaseHandlers`, but their default implementations are no-ops. No accepted pure Shambler planner or executor is connected to those hooks.

**Expected outcome:** A pure Shambler uses shortest-path pursuit with alternating rest. Board-local turn state retains the exact intent and its declared conditions until execution. Ordinary blocked movement produces `Wait`; a player entering the locked movement destination is attacked there without enemy movement; a player leaving a planned attack cell causes a zero-damage miss. No execution branch invokes planning, changes the recorded destination, or follows another target. The next plan is created only at the next planning boundary.

**Scope:** Enemy intent values, definition and state, deterministic pursuit and tie-break, cadence, locked movement/attack events, and isolated integration with the existing turn-phase hooks.

**Non-goals:** No Listener, noise, RNG, hidden aggro, final VFX, multi-enemy initiative/reservations/swaps (`M3.8`), intent UI (`M3.9`), production input/runtime cutover, or legacy enemy migration. Do not change `Enemy.cs`, `GameManager`, scenes, prefabs, generator, assemblies, packages, or settings in these children.

**Dependencies:** `M3.5`; `M3.6.3` was independently accepted on 2026-10-08, including owner-confirmed manual PC smoke. The execution prerequisite is satisfied.

**Allowed file area:** Only the exact source/test paths listed in the selected child, plus their Unity-generated `.meta` companions under section 5.1. Use the existing Turns Contracts/Resolution assemblies rather than introducing an Enemies assembly. The Lead owns roadmap updates and must not include this document in a Developer write scope.

**Readiness gate (Lead-owned):** The owner resolved pursuit, tie-break, attack, damage, cadence, and the same-cell conditional attack on 2026-10-07; [GameDesignContract section 11.3.1](GameDesignContract.md#1131-accepted-shambler-rule) is authoritative. The accepted defaults are whole-board shortest-path pursuit, orthogonal movement/attack, North -> East -> West -> South on equal paths, active -> rest starting active, one cadence advancement per executed enemy phase even on failure, and damage 10/20 for the existing variants. A rest phase never attacks. Before assignment, verify dependencies and the accepted M3.6.3 gate, confirm proposed type paths against current code, reuse equivalent APIs, and seal any adjusted exact allowlist. No additional gameplay choice is delegated to the Developer; statuses remain `Planned` until the execution prerequisites are met.

Each row is one delegation and one independent acceptance/review unit, normally one implementation file plus one focused test file. New test fixtures are reused by later children. Run `M3.7.1` through `M3.7.8`, then `M3.7.11`, `M3.7.9`, and `M3.7.10`; the added conditional-execution child preserves the existing child identifiers. Dependency order, not numerical order, controls assignment. Do not combine rows or implement a later row while preparing an earlier one. The model and executor are exercised with one enemy; batch conflict rules remain in M3.8.

| Child | One observable effect | Primary files | One focused validation |
| --- | --- | --- | --- |
| `M3.7.1` | An immutable intent identifies the action, fixed target, and declared attack-on-entry condition. | `EnemyIntent.cs`, existing `TurnContractsTests.cs` | EditMode `TurnContractsTests` |
| `M3.7.2` | A validated Shambler definition exposes explicit rule/cadence parameters. | `ShamblerDefinition.cs`, `ShamblerModelTests.cs` | EditMode `ShamblerModelTests` |
| `M3.7.3` | One enemy retains and consumes its locked intent without double cadence advancement. | `ShamblerState.cs`, reused `ShamblerModelTests.cs` | EditMode `ShamblerModelTests` |
| `M3.7.4` | The same board snapshot produces the same pursuit intent. | `ShamblerPlanner.cs`, `ShamblerPlannerTests.cs` | EditMode `ShamblerPlannerTests` |
| `M3.7.5` | The planner respects the explicit cadence instead of acting on every opportunity. | reused planner and planner tests | EditMode `ShamblerPlannerTests` |
| `M3.7.6` | A locked `Move` executes exactly or becomes `Wait`. | `ShamblerIntentExecutor.cs`, `ShamblerIntentExecutorTests.cs` | EditMode `ShamblerIntentExecutorTests` |
| `M3.7.7` | An attack result has an immutable presentation event contract. | `EnemyAttackResolvedEvent.cs`, existing `TurnContractsTests.cs` | EditMode `TurnContractsTests` |
| `M3.7.8` | A locked `Attack` hits its recorded target or misses at the same cell. | reused executor and executor tests | EditMode `ShamblerIntentExecutorTests` |
| `M3.7.11` | A player occupying the locked movement destination receives one same-cell attack. | reused executor and executor tests | EditMode `ShamblerIntentExecutorTests` |
| `M3.7.9` | An accepted turn consumes the old intent and plans the next one through existing hooks. | `ShamblerTurnPhases.cs`, existing `TurnControllerTests.cs` | EditMode `TurnControllerTests` |
| `M3.7.10` | One controller-level regression distinguishes a fixed-cell miss from hidden pursuit replanning. | existing `TurnControllerTests.cs` only | EditMode the named regression test |

**Acceptance criteria:** All eleven children are `Done`; identical state yields identical intent; North/East/West/South tie-break examples are explicit; planning does not mutate board/run/cadence; definition/state own the active/rest cycle; ordinary blocked movement produces `Wait`; the same-cell player-entry condition produces one attack, no movement, and subsequent rest; planned attacks miss without following an escaped player; both 10/20 damage variants are covered; rejected and terminal commands preserve the accepted turn contract. Multi-enemy conflicts and player-facing display remain M3.8/M3.9 work, not implementation gates for this umbrella.

**Test plan:** The child filters collectively cover directions, obstacles, tie-breaks, active/rest cadence, locked-target invalidation, attack hits/misses and range, same-cell conditional attacks, rest-phase adjacency, initial planning, and accepted/rejected/terminal phase behavior. These are planned EditMode gates, not claims that tests already exist or have passed.

**Save and compatibility impact:** No save schema change. Intent and cadence state live only for the current board; intents are not persisted between boards. Mid-board save remains `Deferred`.

**Required handoff:** Link each child's independent validation/review evidence; provide the one-sentence player-readable AI rule, complete tie-break examples, and traces of initial planning -> accepted action -> locked movement, hit, miss, or `Wait` -> next planning/rest. Record the conditional-visibility requirement left for M3.9 without activating production enemies here.

---

## `M3.7.1` - Immutable enemy intent contract

**Status:** `Done` — direct Lead implementation accepted 2026-10-08 after focused Unity validation (22/22) and independent Reviewer `PASS`; the user authorized discarding the failed local attempt.
**Priority:** P0
**Related contract:** section 11.1.

**Rationale:** Execution cannot preserve a plan unless the plan captures its action and target as immutable data.

**Current behavior:** Turn events and stable grid/entity IDs exist, but there is no accepted enemy-intent value contract.

**Expected outcome:** A caller can create and inspect a valid `Move`, `Attack`, or `Wait` intent without Unity dependencies or mutable target references. `Move` captures its fixed destination and explicit attack-on-player-entry condition; `Attack` captures the player identity and original target cell.

**Scope:** Add only the intent value contract and focused value/validation tests. Capture the actor and the target identity/cell required by the approved action policy.

**Non-goals:** No definition, enemy-state owner, planner, executor, cadence, or phase wiring.

**Dependencies:** `M3.5`; the umbrella readiness gate for intent target semantics.

**Allowed file area:** `Assets/Scripts/Core/Turns/Contracts/EnemyIntent.cs`; `Assets/Tests/EditMode/TurnContractsTests.cs`.

**Acceptance criteria:** All three intent kinds are representable; invalid payloads fail explicitly; previously created intents cannot change when caller-owned data changes; no Unity object, clock, or RNG is referenced.

**Test plan:** EditMode filter `HallowBlaze.Tests.EditMode.TurnContractsTests`, extended only with intent value cases.

**Save and compatibility impact:** No schema change; this value is board-local and not a save DTO.

**Required handoff:** Payload examples for each intent kind, immutable-target semantics, and exact focused-test results.

### Implementation handoff (2026-10-08)

The user authorized Git recovery of the failed local attempt and direct implementation by the Lead. Recovery restored the existing fixture and roadmap, removed the failed new asset with its metadata and the worker's temporary project, and verified a clean worktree before writing. Baseline: branch `M3/PureShamblerModel`, commit `6f0eaea0febaae0e2ba4adc9f15777193a784de8`. Branch and `HEAD` remain unchanged; no commit was created.

[EnemyIntent.cs](../Assets/Scripts/Core/Turns/Contracts/EnemyIntent.cs) defines `EnemyIntentKind` and a sealed, getter-only `EnemyIntent`. The actor, action, target identity, target cell, and declared condition are copied scalar values. Move retains the fixed destination and original player's identity with `AttackOnPlayerEntry = true`; attack retains its original player and cell without that condition; wait has no target or condition. Undefined kinds, missing targets, self-targets, and contradictory fields fail explicitly. Zero/negative IDs and origin/extreme coordinates are valid; board bounds and action legality are deliberately validated elsewhere.

```csharp
var actorId = new EntityId(0);
var playerId = new EntityId(-1);
var move = new EnemyIntent(actorId, EnemyIntentKind.Move,
    new GridPosition(0, 1), playerId, attackOnPlayerEntry: true);
var attack = new EnemyIntent(actorId, EnemyIntentKind.Attack,
    new GridPosition(1, 0), playerId);
var wait = new EnemyIntent(actorId, EnemyIntentKind.Wait);
```

Changing caller-owned IDs or cell arrays cannot modify an existing intent. The conditional attack refers only to the move's recorded cell and player; it is not a new target search. The contract has English XML documentation and no Unity, clock, RNG, planner, or executor dependency. Unity generated only the new asset's `.meta`; no existing metadata was replaced.

Focused validation:

```powershell
unity test "D:\Repos\HallowBlaze\HallowBlaze" --mode EditMode --filter HallowBlaze.Tests.EditMode.TurnContractsTests --output "$results\editmode.xml" --timeout 240 -- -nographics -logFile "$results\editmode.log"
```

`$results` was the external session directory `HB-M371-direct-20261008`, not a project directory. Unity `6000.3.21f1` compiled the project and returned CLI exit code `0`. The Lead checked the fresh XML's expected fixture identities: **22/22 passed**, **0 failed**, **0 skipped**, **0 inconclusive**. This includes the original nine contract tests and thirteen intent cases covering all actions, primitive boundary values, invalid kinds/payloads, immutable snapshots, and the getter-only public API. `git diff --check` passed. Full-suite and PlayMode tests were not run for this pure value contract.

Independent `qwen-reviewer` verdict: **PASS**, after inspecting the actual source, tests, diff, and all validation branches. Unity's incidental post-test scripting-define change was preserved as external validation evidence and reverted through the authorized Git recovery; final `ProjectSettings` content matches the baseline.

No definition, cadence/state owner, planning, execution, production enemy activation, intent UI, scene/prefab, assembly, package, save schema, or protected agent-configuration change is included. M3.7.2 remains the next, unstarted child; acceptance of this value does not activate production enemies.

---

## `M3.7.2` - Explicit Shambler definition

**Status:** `Done` - direct Lead implementation accepted 2026-10-08 after focused Unity validation (29/29), independent `reviewer` PASS, and owner acceptance of the unverified reviewer-provider limitation.
**Priority:** P0
**Related contract:** sections 11.1 and 11.3.

**Rationale:** The named rule and movement rhythm must be data, not implicit behavior inherited from a prefab or coroutine.

**Current behavior:** No accepted pure definition exposes the parameters required by the Shambler rule.

**Expected outcome:** A valid definition exposes the accepted rule identity, initial active phase, alternating active/rest cadence, orthogonal attack range, and damage 10 or 20 for the existing variants; invalid configuration is rejected before planning or execution.

**Scope:** Add the definition and configuration-validation tests. Use approved parameters without choosing balance values in code.

**Non-goals:** No per-enemy state, intent planning, attacks, production configuration, or ScriptableObject/prefab changes.

**Dependencies:** `M3.5`; the umbrella readiness gate for rule and configuration semantics. This child does not require production integration.

**Allowed file area:** `Assets/Scripts/Core/Turns/Resolution/ShamblerDefinition.cs`; `Assets/Tests/EditMode/ShamblerModelTests.cs`.

**Acceptance criteria:** Cadence and attack configuration are explicit and validated; the rule has one stable name; the definition is pure data and cannot advance a turn or mutate a board/run.

**Test plan:** EditMode filter `HallowBlaze.Tests.EditMode.ShamblerModelTests`, initially covering valid and rejected definitions.

**Save and compatibility impact:** No schema change; no definition is added to persistence in this child.

**Required handoff:** The approved parameter contract, its source-of-truth reference, and rejected-configuration examples.

### Implementation handoff (2026-10-08)

The owner authorized Git cleanup of the failed local definition and direct implementation by the Lead. Cleanup removed only the task-attributable file and restored a clean worktree before implementation. Baseline: Git root `D:/Repos/HallowBlaze`, branch `M3/ExplicitShamblerDefinition`, commit `6331c4e97b3324945963398c61faef560a912d48`. Branch and `HEAD` remain unchanged; the Lead created no commit and did not alter the owner's staging.

[ShamblerDefinition.cs](../Assets/Scripts/Core/Turns/Resolution/ShamblerDefinition.cs) implements immutable configuration in the existing Resolution assembly. Its source of truth is [GameDesignContract section 11.3.1](GameDesignContract.md#1131-accepted-shambler-rule), the accepted owner decision of 2026-10-07.

| Parameter | Accepted contract |
| --- | --- |
| `RuleName` | `Shortest-path pursuit with alternating rest`, fixed for both variants |
| `InitialPhase` | `ShamblerPhase.Active`, not configurable |
| `ActivePhaseTurns` / `RestPhaseTurns` | Exactly 1 / 1 executed enemy phases |
| `AttackRange` / `OrthogonalAttacksOnly` | Exactly one grid cell / always true |
| `Damage` | Exactly 10 HP for the existing Enemy1 variant or 20 HP for Enemy2 |

```csharp
var enemy1 = new ShamblerDefinition(10);
var enemy2 = new ShamblerDefinition(20, activePhaseTurns: 1, restPhaseTurns: 1, attackRange: 1);
```

Unsupported damage such as 0, 11, or 21; active/rest lengths other than 1; and attack ranges other than 1 throw `ArgumentOutOfRangeException` at construction with the offending parameter and value. Initial rest, an alternate rule, and diagonal attacks cannot be configured. All properties are getter-only scalar/string values; no mutable collection, cadence advancement, planning, execution, or board/run mutation is exposed. `ShamblerPhase` is a value enum, not a state owner. Public APIs have English XML contract documentation.

[ShamblerModelTests.cs](../Assets/Tests/EditMode/ShamblerModelTests.cs) covers both accepted damage variants, explicit/default configuration, all four rejection branches with boundary values, immutable API/fields, and the existing Resolution assembly's independence from Unity. Unity generated only the two new assets' metadata; no existing GUID was edited.

Lead-owned validation, Unity `6000.3.21f1`:

```powershell
unity test "D:\Repos\HallowBlaze\HallowBlaze" --mode EditMode --filter HallowBlaze.Tests.EditMode.ShamblerModelTests --output "$env:TEMP\HB-M372-direct-20261008-71c5fc4e.xml" --timeout 240 -- -nographics -logFile "$env:TEMP\HB-M372-direct-20261008-71c5fc4e.log"
```

Unity import/compilation and the CLI command succeeded with exit code 0. The Lead parsed the fresh external XML report and confirmed the exact `HallowBlaze.Tests.EditMode.ShamblerModelTests` fixture: **29/29 passed**, **0 failed**, **0 skipped**, **0 inconclusive**, executed on 2026-10-08 at 14:59:20Z. Changed-file editor diagnostics reported no errors. Tracked and new-file diff checks found no whitespace errors, with only the existing LF/CRLF normalization warning. Full-suite and PlayMode tests were not run for this pure definition; no tests were rerun for the documentation-only closeout.

Independent read-only `reviewer` verdict: **PASS**, with no material defects after inspecting the actual code, configuration-validation branches, tests, diff, metadata, and Lead-owned validation evidence. The invocation used the configured reviewer without a runtime model override. The actual provider/model routing was not exposed; the agent's self-introduction did not establish it. The owner explicitly authorized closing this card despite that limitation. No Copilot-provider attribution is claimed.

Unity removed `SENTIS_ANALYTICS_ENABLED` from the Standalone scripting defines during validation, leaving `APP_UI_EDITOR_ONLY`. The owner explicitly accepted retaining this sole change in [ProjectSettings.asset](../ProjectSettings/ProjectSettings.asset); it was not reverted. No other task-attributable settings, package, assembly, scene/prefab, persistence, or protected agent-configuration change is included.

Scope is the definition, focused fixture, their Unity-generated metadata, the owner-approved scripting-define removal, and this Lead-owned roadmap closeout. Production enemies remain inert. M3.7.3 is the next unstarted child; M3.7 remains `Planned` until all eleven children are independently accepted.

---

## `M3.7.3` - Board-local enemy state and intent retention

**Status:** `Done` - direct Lead implementation accepted 2026-10-08 after focused Unity validation (58/58), independent `reviewer` PASS, and owner acceptance without reviewer-provider confirmation.
**Priority:** P0
**Related contract:** sections 11.1 and 11.3.

**Rationale:** One board-local owner must retain the intent and cadence phase until consumption, independently of animation timing.

**Current behavior:** Definitions and intent values are available after M3.7.1/M3.7.2, but no enemy state owns their lifecycle.

**Expected outcome:** One enemy retains a locked intent unchanged until it is consumed once. Fresh state starts active; consuming either an active or resting phase advances the active/rest cycle once, including unsuccessful active opportunities.

**Scope:** Add pure state keyed by `EntityId`, its definition association, cadence phase, and lock/consume/reset operations. Read position from `BoardState`; do not create another position authority.

**Non-goals:** No pathfinding, board/run mutation, movement/damage, event emission, production runtime binding, or multi-enemy store.

**Dependencies:** `M3.7.1`, `M3.7.2`; the umbrella readiness gate for initial phase and consumption semantics.

**Allowed file area:** `Assets/Scripts/Core/Turns/Resolution/ShamblerState.cs`; existing `Assets/Tests/EditMode/ShamblerModelTests.cs` from M3.7.2.

**Acceptance criteria:** Locking preserves the exact intent; accidental overwrite/double consumption cannot silently advance cadence; read/plan operations do not advance it; a fresh board starts with no retained previous-board intent. Board/run state is untouched.

**Test plan:** EditMode filter `HallowBlaze.Tests.EditMode.ShamblerModelTests`, extended with lock/consume/reset and cadence-transition cases.

**Save and compatibility impact:** No schema change; state is discarded with its board, not copied into `ProfileState` or persisted `RunState`.

**Required handoff:** A short state-transition table including first plan, one consumption, duplicate consumption, and fresh-board reset.

### Acceptance (2026-10-08)

The owner explicitly assigned implementation to the Lead. [ShamblerState.cs](../Assets/Scripts/Core/Turns/Resolution/ShamblerState.cs) owns one enemy's exact locked intent and once-only cadence consumption without storing position or mutating board/run state. The existing [ShamblerModelTests.cs](../Assets/Tests/EditMode/ShamblerModelTests.cs) adds 29 state cases; fresh Unity XML confirms 58/58 passed, zero failed, skipped, or inconclusive. Compilation, changed-file diagnostics, scope/integrity, and diff checks passed. Branch `M3/ExplicitShamblerDefinition` and baseline `f1e388850972f0b7a9ff691bb00d6c2382ba95a8` remain unchanged.

Independent read-only `reviewer` returned PASS without a runtime model override. On 2026-10-08 the owner explicitly accepted this review without provider confirmation, resolving the sole acceptance blocker; no provider attribution is claimed. Code and test content still match the validated and reviewed candidate. Tests were not rerun for this documentation-only closeout. M3.7.4 is the next unstarted child; M3.7 remains `Planned` until all eleven children are independently accepted. Production enemies remain inert, with no save, scene/prefab, assembly, package, settings, or protected-configuration changes.

| Operation | Retained intent | Cadence effect |
| --- | --- | --- |
| Fresh state / first lock | None initially; first lock retains the exact actor-matching intent | Starts Active; locking and reads do not advance |
| Consume active opportunity, including an unsuccessful action or wait | Returns the exact intent and clears it | Active -> Rest once |
| Lock and consume rest | Rest accepts only Wait; consumption clears it | Rest -> Active once |
| Duplicate consume / overwrite attempt | Explicit exception; existing state preserved | No advancement |
| Fresh-board reset | Discards the previous-board intent; preserves actor and definition | Restores initial Active; repeated reset is idempotent |

---

## `M3.7.4` - Deterministic pursuit planner

**Status:** `Done` - direct Lead implementation accepted 2026-10-09 after focused Unity validation (51/51) and independent `reviewer` PASS.
**Priority:** P0
**Related contract:** sections 11.1 and 11.3.

**Rationale:** Pursuit must be explainable from the authoritative grid, including ties and blocked routes.

**Current behavior:** Intent/definition/state contracts exist, but no pure function chooses a Shambler action.

**Expected outcome:** For an active opportunity, identical board and enemy/player state produce the same `Move`, `Attack`, or `Wait` intent: orthogonally adjacent legal player target -> attack; otherwise one shortest-path step with North -> East -> West -> South ties, or wait if unreachable. A move retains the declared same-cell attack condition.

**Scope:** Implement pursuit, action selection, grid legality, and explicit path/direction tie-break for one enemy. Use existing board layers, bounds, and actor occupancy rather than physics. This child handles eligible opportunities only; cadence eligibility is added in M3.7.5.

**Non-goals:** No state advancement, locked execution, damage, RNG, hidden aggro, multi-enemy conflict solver, or phase wiring.

**Dependencies:** `M3.7.3`; the umbrella readiness gate for pursuit, tie-break, and attack selection/range.

**Allowed file area:** `Assets/Scripts/Core/Turns/Resolution/ShamblerPlanner.cs`; `Assets/Tests/EditMode/ShamblerPlannerTests.cs`.

**Acceptance criteria:** Directions, obstacles, unreachable targets, attack-range boundaries, and equal alternatives follow the approved rule; insertion order cannot change the result; planning leaves board/run/enemy state unchanged.

**Test plan:** EditMode filter `HallowBlaze.Tests.EditMode.ShamblerPlannerTests` with fixed grid fixtures and explicit tie-break expectations.

**Save and compatibility impact:** No schema change; the planner neither loads nor writes save data.

**Required handoff:** The one-sentence AI rule and complete tie-break examples with expected intent payloads.

### Acceptance (2026-10-09)

On an eligible opportunity, Shambler attacks a legally reachable orthogonal neighbor, otherwise takes one step along a shortest legal route using North -> East -> West -> South ties, or waits if unreachable.

[ShamblerPlanner.cs](../Assets/Scripts/Core/Turns/Resolution/ShamblerPlanner.cs) performs read-only BFS using authoritative bounds, walkable terrain, obstacle traits, and actor occupancy. The player is a terminal target, never a movement destination; items do not block. Missing or incorrectly classified actors produce wait, null dependencies fail explicitly, and integer-coordinate limits do not overflow. Planning neither consumes cadence nor replaces a locked intent and has no run, save, Unity, or RNG dependency. Cadence eligibility remains M3.7.5; production enemies remain inert.

Complete equal-first-step examples from enemy cell `(3,3)`, with walkable terrain and no other blockers:

| Equal alternatives | Player cell | Impassable obstacle | Move target cell |
| --- | --- | --- | --- |
| North / East | `(4,4)` | none | `(3,4)` |
| North / West | `(2,4)` | none | `(3,4)` |
| North / South | `(5,3)` | `(4,3)` | `(3,4)` |
| East / West | `(3,5)` | `(3,4)` | `(4,3)` |
| East / South | `(4,2)` | none | `(4,3)` |
| West / South | `(2,2)` | none | `(2,3)` |

Each table payload has `ActorId = 0`, `Kind = Move`, `TargetId = -1`, the listed fixed `TargetPosition`, and `AttackOnPlayerEntry = true`. A legal player at `(3,4)` instead yields `Attack` with the same IDs, target `(3,4)`, and no entry condition. An unreachable player yields `Wait` with actor `0`, no target cell/identity, and no condition. Shorter routes take precedence over direction priority.

Lead-owned Unity `6000.3.21f1` compilation and EditMode filter `HallowBlaze.Tests.EditMode.ShamblerPlannerTests` passed: fresh external XML confirms **51/51 passed**, zero failed, skipped, inconclusive, or foreign-fixture cases. [ShamblerPlannerTests.cs](../Assets/Tests/EditMode/ShamblerPlannerTests.cs) covers directions, all six tie pairs, shortest detours, layer legality, disconnected regions, full-board pursuit, bounds, insertion order, and unchanged board/enemy state. Changed-file diagnostics, whitespace, and closed-scope checks passed; independent read-only `reviewer` returned **PASS** without a runtime model override. No provider attribution is claimed. Full-suite and PlayMode checks were not run for this isolated pure-domain addition.

Baseline Git root `D:/Repos/HallowBlaze`, branch `M3/DeterministicPursuitPlanner`, and `HEAD` `8b50d7c54a27d45122083f92beae709ea7f84c0f` remain unchanged. Changes are limited to the planner, its fixture, their Unity-generated metadata, and this roadmap closeout; no commit, staging, settings, package, assembly, scene/prefab, persistence, or protected-configuration change is included. M3.7.5 is next; M3.7 remains `Planned` until all eleven children are accepted.

---

## `M3.7.5` - Cadence-aware planning

**Status:** `Done` - direct implementation accepted 2026-10-09 after focused Unity EditMode validation (59/59) and independent `reviewer` PASS.
**Priority:** P0
**Related contract:** section 11.3.

**Rationale:** A visible movement rhythm must derive from definition/state, not elapsed frames or callback counts.

**Current behavior:** The planner handles eligible opportunities, and state exposes cadence, but the planner does not yet apply eligibility.

**Expected outcome:** The initial active phase yields the accepted action, the following rest phase yields `Wait` even beside the player, and the cycle repeats without planning advancing state.

**Scope:** Extend the existing planner only to apply the approved cadence policy. Reuse the state transitions accepted in M3.7.3 rather than introducing another counter.

**Non-goals:** No new rule/balance choice, state-owner changes, timer, executor, production wiring, or multi-enemy scheduling.

**Dependencies:** `M3.7.4`.

**Allowed file area:** Existing `Assets/Scripts/Core/Turns/Resolution/ShamblerPlanner.cs`; existing `Assets/Tests/EditMode/ShamblerPlannerTests.cs`.

**Acceptance criteria:** First phase and a complete cadence cycle match the approved policy; repeated planning at one phase returns the same intent without advancement; cadence gating does not change the accepted pursuit tie-break.

**Test plan:** EditMode filter `HallowBlaze.Tests.EditMode.ShamblerPlannerTests`, extended with a table-driven cadence cycle.

**Save and compatibility impact:** No schema change; cadence remains board-local.

**Required handoff:** The phase -> intent table and confirmation that no planning call consumes a cadence step.

### Acceptance (2026-10-09)

[ShamblerPlanner.cs](../Assets/Scripts/Core/Turns/Resolution/ShamblerPlanner.cs) reads the existing board-local phase and returns target-free `Wait` during rest. Active pursuit and the North -> East -> West -> South tie-break are unchanged. Both 10/20 HP variants follow the same cycle:

| Phase | Legal adjacent player | Legal pursuit route | No legal route |
| --- | --- | --- | --- |
| Initial Active | Attack | Move | Wait |
| Rest | Wait | Wait | Wait |
| Next Active | Attack | Move | Wait |
| Next Rest | Wait | Wait | Wait |

Only the existing `ConsumeIntent()` transition advances to the next row, including after an unsuccessful active opportunity. No `Plan` call consumes a cadence step or changes the board, definition, or exact locked intent. [ShamblerPlannerTests.cs](../Assets/Tests/EditMode/ShamblerPlannerTests.cs) verifies two complete cycles, repeated planning, rest beside the player, and unchanged pursuit selection. Production enemies remain inert; M3.7.6 is next and M3.7 remains `Planned`.

---

## `M3.7.6` - Locked movement and wait execution

**Status:** `Done` - accepted 2026-10-09 after focused Unity EditMode validation (26/26) and independent Reviewer `PASS`. Direct Lead implementation; the owner removed the routing-confirmation gate. No Developer agent was invoked.
**Priority:** P0
**Related contract:** sections 10.2 and 11.1.

**Rationale:** A move must use its recorded destination even when the board has changed since planning.

**Current behavior:** A cadence-aware intent can be retained, but no executor applies a locked movement action.

**Expected outcome:** A locked `Move` moves its actor to the recorded legal empty cell or resolves as `Wait`; an explicit `Wait` leaves position/resources unchanged. This isolated foundation does not yet implement the player-entry attack condition; M3.7.11 must add it before phase integration or umbrella acceptance.

**Scope:** Add one-enemy execution of `Move`/`Wait`, revalidate against current board state, and append the existing movement/wait event payloads. Consume the intent/cadence once using M3.7.3 state semantics. `Attack` is explicitly unsupported until M3.7.8. Preserve the conditional intent payload without applying damage until M3.7.11; no production activation occurs in this intermediate step.

**Non-goals:** No planner call during execution, retargeting, damage, extra player cost/turn, environment rule, initiative/reservation solver, or production binding.

**Dependencies:** `M3.7.5`.

**Allowed file area:** `Assets/Scripts/Core/Turns/Resolution/ShamblerIntentExecutor.cs`; `Assets/Tests/EditMode/ShamblerIntentExecutorTests.cs`.

**Acceptance criteria:** Legal movement updates authoritative occupancy once; a now-blocked/occupied target gives `Wait` without replacement movement; stale/missing actors have no board/run effect; event facts match the actual outcome; no additional player action cost is applied.

**Test plan:** EditMode filter `HallowBlaze.Tests.EditMode.ShamblerIntentExecutorTests` for legal movement, explicit wait, target invalidation, and stale actor handling.

**Save and compatibility impact:** No schema change; execution only mutates the active board and board-local enemy state.

**Required handoff:** Locked intent -> resulting position/event examples, including a blocked destination, and confirmation that no planner is invoked.

---

## `M3.7.7` - Immutable attack-result event

**Status:** `Done` - accepted 2026-10-09 after focused Unity EditMode validation (29/29) and independent Reviewer `PASS`; direct Lead implementation.
**Priority:** P0
**Related contract:** sections 10.2 and 11.1.

**Rationale:** Attack execution needs a fact payload for later presentation; adding that contract must not also activate damage or production animation.

**Current behavior:** Generic `GameEvent` and movement/wait events exist; the required attack-result payload must be confirmed at readiness.

**Expected outcome:** An immutable event describes an attempted attack at its fixed cell, with a hit/miss outcome and actual health effect, without requiring presentation to recalculate targets or damage.

**Scope:** Add the missing attack-result payload and its contract tests only. If an equivalent event already exists, reuse and verify it; do not add a duplicate type. The Lead seals that reduced exact scope before delegation.

**Non-goals:** No executor changes, damage application, planner, death decision, presenter, or VFX.

**Dependencies:** `M3.7.1`, `M3.7.2`; the umbrella readiness gate for attack semantics. This contract-only child may be accepted before movement execution; it does not activate enemies.

**Allowed file area:** Proposed `Assets/Scripts/Core/Turns/Contracts/EnemyAttackResolvedEvent.cs`; existing `Assets/Tests/EditMode/TurnContractsTests.cs`. An equivalent existing payload requires an explicit adjusted allowlist, not a wildcard.

**Acceptance criteria:** The payload identifies the attacker, fixed target cell, hit/miss result, actual affected target where present, and actual health change. It represents an empty-cell miss with zero damage as well as 10/20 hits. Data is immutable and Unity-free; creating/reading an event never mutates board/run state.

**Test plan:** EditMode filter `HallowBlaze.Tests.EditMode.TurnContractsTests`, extended only with attack-event payload cases.

**Save and compatibility impact:** No schema change; events are turn results, not persisted DTOs.

**Required handoff:** The payload contract, example values, and the reuse-versus-new-type decision.

---

## `M3.7.8` - Locked attack execution

**Status:** `Done` - accepted 2026-10-09 after focused Unity EditMode validation (52/52) and independent Reviewer `PASS`; direct Lead implementation.
**Priority:** P0
**Related contract:** sections 10.2 and 11.1.

**Rationale:** An attack must not follow a player who moved away or hit a replacement occupant selected after the player's action. A visible swing at the original cell remains a miss, not a new plan.

**Current behavior:** The executor handles locked movement/wait, and an attack event contract is available, but attack effects are not implemented.

**Expected outcome:** A locked `Attack` deals its variant's 10/20 damage once to the original player still on the recorded legal cell. An escaped or missing target produces a fixed-cell attack miss with zero damage; a stale source or illegal attack cannot deal damage. No branch retargets or becomes movement.

**Scope:** Extend the existing executor with target/range revalidation, health mutation through the existing `RunState` API, and the accepted attack event. Consume the intent once through existing enemy-state semantics. Leave terminal checks to `TurnController`.

**Non-goals:** No pursuit changes, opportunity attack, replacement target, new attack balance, independent death/save lifecycle, additional player cost, multi-enemy ordering, or production binding.

**Dependencies:** `M3.7.6`, `M3.7.7`.

**Allowed file area:** Existing `Assets/Scripts/Core/Turns/Resolution/ShamblerIntentExecutor.cs`; existing `Assets/Tests/EditMode/ShamblerIntentExecutorTests.cs`.

**Acceptance criteria:** Orthogonal range boundaries and recorded target identity/cell follow section 11.3.1; 10/20 hits and event effects occur once; escaped, missing, or replaced targets cause an attack miss and no damage; illegal attacks cannot hit; attempted active attacks advance to rest once; movement/wait behavior remains unchanged; execution never invokes planning.

**Test plan:** EditMode filter `HallowBlaze.Tests.EditMode.ShamblerIntentExecutorTests`, extended with both damage variants, orthogonal range boundaries, escaped/replaced target misses, zero-damage miss events, and duplicate-consumption cases.

**Save and compatibility impact:** No schema change; health uses existing run state, while intent/cadence remain board-local.

**Required handoff:** Locked target -> actual health/event examples and confirmation that terminal handling remains with the controller.

---

## `M3.7.9` - Shambler adapter for existing turn phases

**Status:** `Done` - accepted 2026-10-09 after focused Unity EditMode validation (35/35) and independent Reviewer `PASS`; direct Lead implementation.
**Priority:** P0
**Related contract:** sections 10.2 and 11.1.

**Rationale:** The independently accepted planner and executor must use the existing phase boundaries, not create another turn controller or production gameplay path.

**Current behavior:** All Shambler components work in isolation, but `TurnPhaseHandlers` still defaults to no-op enemy phases.

**Expected outcome:** An isolated controller with one Shambler executes the retained intent in phase 5 and retains the next plan in phase 8, exactly once per accepted nonterminal turn.

**Scope:** Add a thin adapter supplying existing `ExecuteLockedIntents`/`PlanNextIntents` delegates. Expose initial planning before the first command, without advancing cadence or mutating board/run. Compose it with a controller in focused tests only; do not alter the controller's phase order or the production runtime importer.

**Non-goals:** No new AI algorithm/state owner, changes to `TurnController`/`TurnPhaseHandlers`, environment behavior, multi-enemy composition, production `GameManager`/`Enemy.cs` wiring, legacy removal, or intent UI.

**Dependencies:** `M3.7.8`, `M3.7.11`.

**Allowed file area:** `Assets/Scripts/Core/Turns/Resolution/ShamblerTurnPhases.cs`; existing `Assets/Tests/EditMode/TurnControllerTests.cs`.

**Acceptance criteria:** Initial active intent exists before first input; phase 5 uses its recorded target/condition rather than planning again; phase 8 publishes only the next intent; blocked actions, misses, and conditional hits are followed by one rest phase; rest never attacks despite adjacency; rejected commands do not consume intent/cadence or emit enemy effects; phase-4 terminal outcomes skip enemy execution; phase-7 terminal outcomes skip next planning; environment order and player cost remain unchanged.

**Test plan:** EditMode filter `HallowBlaze.Tests.EditMode.TurnControllerTests`, extended with single-enemy initialization and accepted/rejected/terminal phase traces, including attack-induced death.

**Save and compatibility impact:** No schema change; a fresh adapter/state is composed per board. Tests use isolated in-memory board/run data, not a player's profile.

**Required handoff:** Initial and subsequent turn traces, hook ownership, and exact behavior still excluded from production and M3.8/M3.9.

---

## `M3.7.10` - Fixed-cell attack miss regression

**Status:** `Done` - accepted 2026-10-09 after the exact focused Unity EditMode regression passed (1/1) and independent Reviewer `PASS`; direct Lead implementation.
**Priority:** P0
**Related contract:** sections 10.2 and 11.1.

**Rationale:** Unit checks alone may miss accidental replanning at the controller boundary after player mutation.

**Current behavior:** The isolated controller path is covered, but it needs one explicit regression that would fail if phase 5 replaced the pre-input intent.

**Expected outcome:** One regression proves that a planned `Attack` misses at its original cell after the player's accepted move away, even when replanning the resulting board in an active phase would choose pursuit movement.

**Scope:** Add one named EditMode regression to the existing controller test fixture. Capture the initial intent, submit the player action, and assert old-intent execution versus separately expected next-phase planning.

**Non-goals:** No production implementation changes, executor/planner repair, extra test fixture, multi-enemy conflict case, replay framework, UI, or manual gameplay activation.

**Dependencies:** `M3.7.9`.

**Allowed file area:** Existing `Assets/Tests/EditMode/TurnControllerTests.cs` only.

**Acceptance criteria:** `LockedShamblerAttack_PlayerLeavesTarget_MissesWithoutReplanning` checks one player turn/cost, unchanged enemy position, a miss event at the original attack cell with zero health change in phase 5, and next planning only at phase 8, producing the required rest intent. The fixture is chosen so fresh active-phase pursuit would move toward the escaped player; hidden replanning cannot also pass by returning the expected miss. Same-cell movement-to-attack is tested separately in M3.7.11 and must not be mistaken for a replan failure.

**Test plan:** EditMode filter `HallowBlaze.Tests.EditMode.TurnControllerTests.LockedShamblerAttack_PlayerLeavesTarget_MissesWithoutReplanning`; require exactly one passing test with that identity.

**Save and compatibility impact:** None; in-memory regression only.

**Required handoff:** The initial and post-player grid/intent examples, the behavior the regression discriminates, and its exact identity/result. A failure is evidence against umbrella acceptance, not permission to expand this test-only delegation.

---

## `M3.7.11` - Declared movement-to-attack condition

**Status:** `Done` - accepted 2026-10-09 after focused Unity EditMode validation (61/61) and independent Reviewer `PASS`; direct Lead implementation.
**Priority:** P0
**Related contract:** sections 10.2, 11.1, and the accepted owner decision in 11.3.1.

**Rationale:** The owner's player-entry exception needs its own observable implementation effect, not a hidden target search or an expansion of movement foundation work.

**Current behavior:** Locked movement/wait and planned attacks work in isolation after M3.7.6/M3.7.8, but the player's entry into a movement destination still needs its declared conditional outcome.

**Expected outcome:** If the player occupies the recorded legal movement destination during an active opportunity, the Shambler remains in its original cell and attacks that player there once, then advances to rest.

**Scope:** Extend the existing executor only with the condition already captured in the immutable move intent. Reuse the accepted attack effect/event and intent-consumption path; do not call the planner, choose another target, or add an action.

**Non-goals:** No planner/state/event contract redesign, new target search, friendly fire, attack during rest, movement after an attack, multi-enemy conflict rule, UI, or production activation.

**Dependencies:** `M3.7.6`, `M3.7.8`.

**Allowed file area:** Existing `Assets/Scripts/Core/Turns/Resolution/ShamblerIntentExecutor.cs`; existing `Assets/Tests/EditMode/ShamblerIntentExecutorTests.cs`.

**Acceptance criteria:** Both 10/20 variants hit only the player on the recorded legal destination; enemy position is unchanged; intent and cadence are consumed once and the next phase is rest. A player on a different adjacent cell does not trigger an attack; another enemy or impassable destination gives `Wait`; a missing source has no effect; locked `Wait` never attacks. No extra turn/resource cost or planner invocation occurs.

**Test plan:** EditMode filter `HallowBlaze.Tests.EditMode.ShamblerIntentExecutorTests`, extended with exact-destination player hits for both variants, another-adjacent-cell player, non-player/terrain blockers, rest, and duplicate-consumption cases.

**Save and compatibility impact:** No schema change; existing board/run mutation ownership and board-local cadence remain unchanged.

**Required handoff:** A table of locked cell -> current occupant -> outcome/event -> next cadence phase. Identify the pre-command conditional-visibility requirement still owned by M3.9. This child must be accepted before M3.7.9 binds the executor to controller phases.

---

## `M3.8` - Intent conflicts and stable initiative (tracking umbrella)

**Status:** `Done` - accepted 2026-10-09 after all ten children passed their focused Unity validation and independent review. Live sequential occupancy follows the accepted section 11.2 decision. The batch adapter remains isolated; production composition and intent presentation are not delivered by this umbrella.
**Priority:** P0
**Related contract:** sections 10.2, 11.2, and the accepted Shambler condition in 11.3.1.

**Rationale:** Input collection order must not decide which enemy acts first or enters a contested cell. Ordering, shared-state planning, conflict handling, and controller integration are separate effects; implementing them together would require the Developer to design several cooperating classes before any result could be accepted.

**Current behavior:** The accepted turn core supplies execution/planning hooks and authoritative occupancy. M3.7 now provides the accepted single-enemy model, planner, executor, and cadence. This card describes a follow-up batch path over those APIs, not existing production enemy behavior.

**Expected outcome:** All enemies plan from the same board state without advancing cadence. Locked intents execute serially in stable initiative order; the first legal move into a contested free cell succeeds, later contenders wait, swaps are forbidden, and invalid actions never replan. Ordered events and final board/run/enemy state are identical for every permutation of the same input actors.

**Scope:** Deterministic ordering, batch planning, serial execution, same-destination conflicts, swap prevention, live sequential chain occupancy, stale actors, reuse of Shambler hits/misses/conditional attacks, and isolated binding to existing turn phases.

**Non-goals:** No new AI, group strategy, chain reactions, opportunity attacks, knockback, parallel execution, UI, replay/hash framework, production runtime/input cutover, legacy migration, scene/prefab changes, new assembly, or persistence change. Do not change `Enemy.cs`, `GameManager`, `BoardManager`, `BoardState`, `EntityId`, `TurnController`, packages, or settings.

**Dependencies:** The complete `M3.7` umbrella, not a partially accepted child. This split does not bypass M3.6.3 or start enemy implementation.

**Allowed file area:** Only the selected child's exact source/test paths and their Unity-generated `.meta` companions under section 5.1. All new implementation files belong to the existing Turns Resolution assembly. Reuse one `EnemyBatchTests.cs` fixture throughout; controller integration extends the existing `TurnControllerTests.cs`. The roadmap is Lead-owned, never part of a Developer allowlist.

**Readiness gate (Lead-owned):** Before assignment, read the actual accepted M3.7 APIs and seal a compact packet with the one requested effect, exact allowlist, implementation/test references, a few explicit input -> outcome examples, and the child filter. Confirm reusable operations for retaining plans, executing one intent, and consuming a conflict as `Wait` exactly once without replacing the locked target. Proposed filenames are not permission to duplicate equivalent accepted APIs. If a required operation is absent or needs changes outside the child, stop and define a separate bounded prerequisite; do not ask the Developer to redesign neighboring classes inside this assignment.

**Accepted owner decision:** Section 11.2, "Accepted sequential occupancy - owner decision 2026-10-09", chooses live sequential occupancy. A later actor may enter an earlier actor's vacated source; an actor blocked before its predecessor moves waits without a retry. The contract seals 2-3 actor examples for both initiative orders and blocked leaders. M3.8.5/M3.8.6 and final integration must preserve that policy and the existing no-swap rule.

Run the children in order as separate delegations. Foundation children are validated in isolation and must not be wired into production or treated as a complete batch implementation. The final adapter is assigned only after the planner, executor, and every conflict branch have passed their own gates.

| Child | One observable effect | Primary files | One focused validation |
| --- | --- | --- | --- |
| `M3.8.1` | A detached enemy list has stable initiative order. | `EnemyInitiativeOrder.cs`, new `EnemyBatchTests.cs` | EditMode `InitiativeOrder_IsStableAndDetached` |
| `M3.8.2` | Every next intent is planned from the same unchanged board state. | `EnemyBatchPlanner.cs`, reused batch tests | EditMode `BatchPlanning_UsesOneBoardState` |
| `M3.8.3` | Nonconflicting locked intents execute once in initiative order. | `EnemyBatchExecutor.cs`, reused batch tests | EditMode `BatchExecution_NonconflictingIntentsExecuteOnce` |
| `M3.8.4` | An initially free contested destination has one legal winner. | reused executor and batch tests | EditMode `ContestedDestination_FirstLegalMoveWins` |
| `M3.8.5` | Two enemies cannot exchange their source cells. | reused executor and batch tests | EditMode `Swap_IsBlockedForBothInitiativeOrders` |
| `M3.8.6` | A movement chain follows the explicitly approved occupancy policy. | reused executor and batch tests | EditMode `MovementChain_UsesApprovedOccupancyPolicy` |
| `M3.8.7` | A removed source actor cannot act or reserve a destination. | reused executor and batch tests | EditMode `RemovedActor_DoesNotActOrReserve` |
| `M3.8.8` | Batch execution preserves the accepted Shambler attack outcomes. | reused executor and batch tests | EditMode `BatchAttacks_PreserveLockedOutcomes` |
| `M3.8.9` | The controller runs one complete enemy batch per eligible turn. | `EnemyBatchTurnPhases.cs`, existing controller tests | EditMode `EnemyBatchPhases_RespectControllerBoundaries` |
| `M3.8.10` | Input permutations preserve outcomes and ordered event payloads. | reused `EnemyBatchTests.cs` only | EditMode `InputPermutations_PreserveOutcomesAndOrderedEvents` |

**Acceptance criteria:** All ten children are `Done`; ascending `EntityId.CompareTo` determines initiative independently of input or view order; planning leaves board/run/cadence unchanged; one legal mover wins a shared free cell; losers consume their opportunity as `Wait`; swaps never occur; chains match the approved decision; missing sources have no gameplay effect; Shambler fixed-cell hits/misses and attack-on-player-entry remain intact; ordered events and authoritative state are invariant under input permutations.

**Test plan:** The child filters cover 2-5 enemies, both relative initiative orders, shared targets, swaps, chains, stale actors, hits/misses, conditional attacks, rest, and controller boundaries. The final regression compares typed event payloads and expected authoritative values rather than only event counts or two equally incorrect runs. These are future EditMode gates, not claims that tests already exist or passed.

**Save and compatibility impact:** No schema change. Initiative ordering and movement reservations belong to one board/phase; they do not survive a new board or alter profile/run persistence.

**Required handoff:** Per-child test/review evidence, the initiative rule, the approved chain-policy reference, and a compact conflict table covering shared destination, swap, chain, removed actor, and conditional attack. Identify the remaining UI and production composition work without implementing it here.

---

## `M3.8.1` - Stable initiative ordering

**Status:** `Done` - accepted 2026-10-09 after the focused Unity EditMode test passed (1/1; all 120 input permutations) and independent Reviewer `PASS`; direct Lead implementation.
**Priority:** P0
**Related contract:** section 11.2.

**Rationale:** A small deterministic ordering contract removes input-list and Unity hierarchy order from every later batch operation.

**Current behavior:** `EntityId.CompareTo` and `BoardState.GetEntities()` already use signed numeric ID order; a batch of M3.7 enemy states needs the same detached ordering.

**Expected outcome:** The same unique enemies produce the same ascending-ID list for any input permutation, without changing the caller's collection.

**Scope:** Add only ordering for the accepted enemy-state type, or reuse an equivalent existing ordering API. Reject duplicate IDs or malformed input explicitly before any enemy operation; do not silently deduplicate. Use `CompareTo`, not arithmetic subtraction or a new initiative stat.

**Non-goals:** No board queries, planning, execution, reservations, cadence changes, or phase wiring.

**Dependencies:** `M3.7` and the umbrella readiness check of actual state APIs.

**Allowed file area:** Proposed `Assets/Scripts/Core/Turns/Resolution/EnemyInitiativeOrder.cs`; `Assets/Tests/EditMode/EnemyBatchTests.cs`.

**Acceptance criteria:** Ordering is detached and deterministic; signed IDs including zero/negative/extreme values follow `CompareTo`; duplicate identities cannot lead to two actions; input and enemy states are unchanged.

**Test plan:** EditMode filter `HallowBlaze.Tests.EditMode.EnemyBatchTests.InitiativeOrder_IsStableAndDetached`, with parameterized permutations and invalid-input cases.

**Save and compatibility impact:** None; no IDs or initiative data are persisted or reassigned.

**Required handoff:** Input IDs -> ordered IDs examples, invalid-input behavior, and exact test identity/count/result.

---

## `M3.8.2` - Shared-state batch planning

**Status:** `Done` - accepted 2026-10-09 after the focused Unity EditMode test passed (1/1; all 24 input permutations) and independent Reviewer `PASS`; direct Lead implementation.
**Priority:** P0
**Related contract:** sections 10.2, 11.1, and 11.2.

**Rationale:** Planning one enemy must not move it or change the board seen by the next enemy.

**Current behavior:** M3.7 provides a pure single-enemy planner and intent retention; M3.8.1 provides a deterministic actor list.

**Expected outcome:** Every enemy receives one next intent computed from the same board state, with retained payloads presented in stable initiative order.

**Scope:** Add a thin loop over ordered enemy states using the existing planner and lock operation. Keep one borrowed unchanged board or detached planning snapshot for the entire call; do not simulate movement between planner calls. Retain each accepted plan without creating another enemy-state store.

**Non-goals:** No new pursuit algorithm, initiative choice, conflict resolution, execution, cadence advancement, board/run mutation, or production wiring.

**Dependencies:** `M3.8.1`.

**Allowed file area:** Proposed `Assets/Scripts/Core/Turns/Resolution/EnemyBatchPlanner.cs`; existing `Assets/Tests/EditMode/EnemyBatchTests.cs`.

**Acceptance criteria:** The same pre-plan values give the same per-ID intent map regardless of input order; board/run/cadence remain unchanged; only next-intent retention changes; a shared planned destination is not secretly replaced with another direction; rest remains `Wait`.

**Test plan:** EditMode filter `HallowBlaze.Tests.EditMode.EnemyBatchTests.BatchPlanning_UsesOneBoardState`, using a fixed multi-enemy board and expected intent payloads.

**Save and compatibility impact:** None; retained plans remain board-local as in M3.7.

**Required handoff:** Before/after board and cadence values, per-ID planned intents, and confirmation that no executor is called.

---

## `M3.8.3` - Serial execution of nonconflicting intents

**Status:** `Done` - accepted 2026-10-09 after focused Unity EditMode validation (3/3; 2/3/5 actor permutations) and independent Reviewer `PASS`; direct Lead implementation.
**Priority:** P0
**Related contract:** sections 10.2 and 11.2.

**Rationale:** Ordered dispatch should be proven before adding any contested-cell or dependency-chain behavior.

**Current behavior:** A single-enemy executor exists, but no accepted batch path sequences its calls and their event output.

**Expected outcome:** A fixed nonconflicting batch executes each retained intent once in ascending initiative and appends each actor's event block in that order.

**Scope:** Add a thin batch executor over the existing ordering and single-enemy executor. Validate the batch structure before dispatch, then preserve each actor's local event order. Use only disjoint legal movement/wait fixtures in this foundation; later children prove conflict and attack cases before integration.

**Non-goals:** No planner calls, conflict policy choice, new event type, duplicate action cost, terminal-controller rewrite, parallel dispatch, or production binding.

**Dependencies:** `M3.8.1`.

**Allowed file area:** Proposed `Assets/Scripts/Core/Turns/Resolution/EnemyBatchExecutor.cs`; existing `Assets/Tests/EditMode/EnemyBatchTests.cs`.

**Acceptance criteria:** Every live fixture actor consumes one retained intent/cadence step, not zero or two; source and destination indexes match expected positions; events are grouped by ascending actor ID without altering their internal order; no player turn/resource cost is added.

**Test plan:** EditMode filter `HallowBlaze.Tests.EditMode.EnemyBatchTests.BatchExecution_NonconflictingIntentsExecuteOnce`, with disjoint moves and planned waits.

**Save and compatibility impact:** None; batch dispatch uses existing authoritative state only.

**Required handoff:** A short ID -> action -> event trace and confirmation that this isolated foundation is not yet the accepted conflict resolver.

---

## `M3.8.4` - One winner for a contested destination

**Status:** `Done` - accepted 2026-10-09 after focused Unity EditMode validation (6/6; 2-4 contenders, invalid earlier candidate, all input permutations, fresh next phase) and independent Reviewer `PASS`; no executor changes were needed.
**Priority:** P0
**Related contract:** section 11.2.

**Rationale:** Several locked movements into one free cell must have one deterministic winner, not one winner per input ordering.

**Current behavior:** Serial dispatch is accepted for disjoint cells; shared destinations need their own verified outcome.

**Expected outcome:** The first legal movement in initiative order enters an initially free contested cell; every later movement contender waits and stays at its source.

**Scope:** Extend or verify the existing executor's same-destination branch. Reuse authoritative occupancy; add phase-local reservations only if needed by the accepted APIs. A failed or invalid earlier candidate must not reserve a cell. Consume each losing live actor's opportunity as `Wait` through the existing M3.7 operation, without overwriting its locked target.

**Non-goals:** No chain/vacated-cell choice, swap solver, attack-target reservation, replanning, another movement choice, persistent reservation state, or executor API redesign.

**Dependencies:** `M3.8.3`.

**Allowed file area:** Existing `Assets/Scripts/Core/Turns/Resolution/EnemyBatchExecutor.cs`; existing `Assets/Tests/EditMode/EnemyBatchTests.cs`.

**Acceptance criteria:** Exactly one legal winner occupies the initially free cell; losers remain at source, emit the existing wait outcome, and advance cadence once; an invalid earlier contender does not block a later legal one; reservations cannot leak into another execution call. If accepted dispatch/occupancy already enforces this behavior, a focused test-only diff is sufficient.

**Test plan:** EditMode filter `HallowBlaze.Tests.EditMode.EnemyBatchTests.ContestedDestination_FirstLegalMoveWins`, parameterized for 2-4 orthogonally adjacent contenders, a fifth unrelated actor, and a nonwinning earlier candidate. Do not invent a fifth legal adjacent source cell.

**Save and compatibility impact:** None; reservations, if used, last only for the current enemy phase.

**Required handoff:** Initiative order, contender legality, winning ID, loser wait/cadence values, and proof of fresh next-phase behavior.

---

## `M3.8.5` - Explicit swap prevention

**Status:** `Done` - accepted 2026-10-09 after focused Unity EditMode validation (4/4; both initiative assignments and input orders) and independent Reviewer `PASS`; no executor changes were needed.
**Priority:** P0
**Related contract:** section 11.2.

**Rationale:** A pair targeting each other's source cells must not bypass actor occupancy or turn into an accidental simultaneous exchange.

**Current behavior:** Initially free contested cells are covered; reciprocal occupied destinations need a separate acceptance case.

**Expected outcome:** Two retained reciprocal moves cannot exchange positions, whichever actor has higher initiative.

**Scope:** Extend or verify swap blocking in the existing batch executor using fixed source/destination pairs. Both live actors resolve as `Wait`, consuming their opportunity once. Reuse current actor occupancy rather than implementing simultaneous movement or a general graph solver. Build an explicit locked-intent fixture; do not weaken the M3.7 planner to make it plan into another enemy's occupied cell.

**Non-goals:** No chain propagation, arbitrary cycle optimizer, future-cell reservation strategy, conditional attacks against other enemies, or production binding.

**Dependencies:** `M3.8.4`.

**Allowed file area:** Existing `Assets/Scripts/Core/Turns/Resolution/EnemyBatchExecutor.cs`; existing `Assets/Tests/EditMode/EnemyBatchTests.cs`.

**Acceptance criteria:** Both source positions and occupancy indexes are unchanged; both actors wait once without replanning; both initiative assignments and input orders have the same no-swap result. Existing correct occupancy may make this a test-only change.

**Test plan:** EditMode filter `HallowBlaze.Tests.EditMode.EnemyBatchTests.Swap_IsBlockedForBothInitiativeOrders`, with swapped ID assignments and reversed input lists.

**Save and compatibility impact:** None; no extra state is persisted.

**Required handoff:** The two-cell fixture, both relative ID assignments, and ordered wait/cadence evidence.

---

## `M3.8.6` - Approved occupancy policy for movement chains

**Status:** `Done` - accepted 2026-10-09 after focused Unity EditMode validation (8/8; 32 chain executions across all input permutations), batch regression validation (23/23), and independent Reviewer `PASS`. Section 11.2 records the owner-approved live sequential occupancy policy. No executor algorithm changes, production binding, or planner changes were needed.
**Priority:** P0
**Related contract:** section 11.2 and the owner-approved chain occupancy decision required by the umbrella.

**Rationale:** The Developer must not infer whether following into a freshly vacated cell is legal from whichever data structure is easiest to implement.

**Current behavior:** Single destinations and swaps are covered. The contract now selects live sequential occupancy, and the existing serial executor needs explicit chain acceptance tests.

**Expected outcome:** A short chain uses exactly the separately approved occupancy policy in both initiative orders, with no implicit cascade or replanning.

**Scope:** Extend only the existing executor's chain occupancy decision. The Lead supplies an accepted decision reference and explicit examples before assignment: A targets B's source, B targets a free cell; and the same chain with B unable to move. Seal expected positions/waits for both initiative orders rather than asking the Developer to choose them. Use explicit retained-intent fixtures to exercise execution-time occupancy; do not change the accepted planner's rule against planning into occupied enemy cells.

**Non-goals:** No owner decision inside implementation, group pathfinding, chain reaction, parallel commit, hidden replan, or modification of `BoardState`/the single-enemy planner.

**Dependencies:** `M3.8.5`; the accepted sequential occupancy owner decision in contract section 11.2, recorded 2026-10-09.

**Allowed file area:** Existing `Assets/Scripts/Core/Turns/Resolution/EnemyBatchExecutor.cs`; existing `Assets/Tests/EditMode/EnemyBatchTests.cs`.

**Acceptance criteria:** A 2-3 actor chain matches the approved expected positions/events for both ID orderings; a blocked leading actor does not cause illegal overlap or invented movement; every executed live actor consumes cadence once. Any occupancy snapshot/reservation remains local to the phase, and the no-swap behavior remains intact.

**Test plan:** EditMode filter `HallowBlaze.Tests.EditMode.EnemyBatchTests.MovementChain_UsesApprovedOccupancyPolicy`, with Lead-supplied expected results, not implementation-derived expectations.

**Save and compatibility impact:** None; no snapshot or reservation is saved.

**Required handoff:** Accepted decision reference and chain table: starting occupancy -> initiative -> expected final cells/waits -> observed result.

---

## `M3.8.7` - Removed actors do not participate

**Status:** `Done` - accepted 2026-10-09 after focused Unity EditMode validation (2/2; removed move and attack sources, all six input permutations each) and independent Reviewer `PASS`; no executor changes were needed.
**Priority:** P0
**Related contract:** sections 11.1, 11.2, and 11.3.1.

**Rationale:** A retained intent can outlive its source actor; it must not reserve space or stop valid actors from executing.

**Current behavior:** Conflict cases use live actors. A source removed after planning needs a focused batch regression.

**Expected outcome:** A removed enemy cannot move, attack, or reserve its intended destination, while remaining live actors continue in initiative order.

**Scope:** Extend or verify stale-source handling in the existing executor. Remove the source in the in-memory fixture after intent retention, before dispatch; preserve the single-enemy stale-source contract and do not manufacture a replacement actor.

**Non-goals:** No entity lifecycle feature, ID reassignment, cleanup of production objects, save migration, new terminal policy, or additional planner call.

**Dependencies:** `M3.8.6`.

**Allowed file area:** Existing `Assets/Scripts/Core/Turns/Resolution/EnemyBatchExecutor.cs`; existing `Assets/Tests/EditMode/EnemyBatchTests.cs`.

**Acceptance criteria:** Removed sources cause no board/run effect or successful action event; they reserve no cell; a later legal actor can still enter an initially free shared destination; surviving actors retain ordered events and one consumption each. An already correct stale-source branch may be verified by a test-only diff.

**Test plan:** EditMode filter `HallowBlaze.Tests.EditMode.EnemyBatchTests.RemovedActor_DoesNotActOrReserve`, covering retained move/attack from a removed source and a surviving contender.

**Save and compatibility impact:** None; tests use isolated board/run state and no real profile directory.

**Required handoff:** Removed source ID, retained intent, actual live actor IDs, absence of stale effects/reservations, and surviving actor results.

---

## `M3.8.8` - Preserve Shambler attack outcomes in a batch

**Status:** `Done` - accepted 2026-10-09 after focused Unity EditMode validation (10/10; both damage variants, five locked outcomes, all six input permutations each) and independent Reviewer `PASS`; no executor changes were needed.
**Priority:** P0
**Related contract:** sections 11.2 and 11.3.1.

**Rationale:** Movement conflict handling must not suppress fixed-cell attacks or reinterpret the explicit player-entry condition as a new plan.

**Current behavior:** M3.7 accepts hits, fixed-cell misses, conditional attacks, and rest in isolation; batch dispatch must preserve those branches.

**Expected outcome:** A multi-enemy phase retains the same per-source hit, miss, conditional attack, or rest outcome as the accepted single-enemy rules, with event blocks in initiative order.

**Scope:** Extend or verify dispatch of the accepted attack outcomes through the existing executor. Reuse existing damage/event APIs; reserve only actual movement destinations, not attacks on the player's occupied cell. Keep fixtures nonlethal so this child does not introduce a death-timing policy.

**Non-goals:** No attack redesign, new balance, new event contract, retargeting, friendly fire, attack during rest, per-enemy terminal short-circuit, UI, or production wiring.

**Dependencies:** `M3.8.7`.

**Allowed file area:** Existing `Assets/Scripts/Core/Turns/Resolution/EnemyBatchExecutor.cs`; existing `Assets/Tests/EditMode/EnemyBatchTests.cs`.

**Acceptance criteria:** Both 10/20 variants preserve actual health change and fixed event cell; escaped players yield zero-damage misses; player entry on the locked movement destination yields one attack without movement; another enemy remains a blocker; rest never attacks. Attack outcomes do not claim a free movement reservation, add a turn/cost, or invoke planning; each executed actor advances cadence once.

**Test plan:** EditMode filter `HallowBlaze.Tests.EditMode.EnemyBatchTests.BatchAttacks_PreserveLockedOutcomes`, using small nonlethal multi-enemy fixtures for each existing outcome.

**Save and compatibility impact:** None; health/cadence retain their accepted owners.

**Required handoff:** Per-ID locked action/condition -> actual event and health change -> next cadence, plus confirmation that no new attack/terminal policy was chosen.

---

## `M3.8.9` - Bind accepted batches to existing turn phases

**Status:** `Done` - accepted 2026-10-09 after focused Unity EditMode validation (6/6; accepted/rest, rejected, exit, starvation, enemy death, and environment death) and controller regression validation (42/42), with independent Reviewer `PASS`. The adapter is composed in tests only; production enemy composition and intent presentation remain pending.
**Priority:** P0
**Related contract:** sections 10.2 and 11.2.

**Rationale:** Phase integration should compose already verified operations rather than implement conflict rules inside the controller.

**Current behavior:** M3.8.2 and M3.8.8 provide independently accepted planning/execution paths; the controller has reusable phase hooks.

**Expected outcome:** One isolated controller executes one retained enemy batch in phase 5 and plans one next batch in phase 8 only when the existing controller permits it.

**Scope:** Add a thin adapter that exposes the existing `TurnPhaseHandlers` delegates and initial batch planning before first input. Reuse the accepted batch planner/executor unchanged. Compose the adapter in tests only; preserve the controller's environment/terminal order, existing phase-7 death check, and single-enemy APIs.

**Non-goals:** No conflict implementation, new state store, change to `TurnController`/`TurnPhaseHandlers`, per-enemy death-timing decision, new command type, production `GameManager`/runtime wiring, UI, or legacy removal.

**Dependencies:** `M3.8.2`, `M3.8.8`.

**Allowed file area:** Proposed `Assets/Scripts/Core/Turns/Resolution/EnemyBatchTurnPhases.cs`; existing `Assets/Tests/EditMode/TurnControllerTests.cs`.

**Acceptance criteria:** Initial intents exist before input; an accepted nonterminal command executes the old batch once, then plans the next batch in the existing phase order; rejected commands preserve all intents/cadence; exit/starvation before phase 5 skip the batch; a lethal enemy phase prevents phase-8 planning through the existing terminal check. One player cost remains one cost; integration never reorders events or activates production enemies.

**Test plan:** EditMode filter `HallowBlaze.Tests.EditMode.TurnControllerTests.EnemyBatchPhases_RespectControllerBoundaries`, parameterized for accepted, rejected, early-terminal, and lethal-enemy outcomes.

**Save and compatibility impact:** None; fresh board-local batch state is composed in memory, with no profile access.

**Required handoff:** Initial/accepted/rejected/terminal phase traces and exact reusable API references. Record production composition and intent presentation as remaining work, not delivered functionality.

---

## `M3.8.10` - Input permutation regression

**Status:** `Done` - accepted 2026-10-09 after focused Unity EditMode validation (4/4; all 152 permutations of the 2-5 actor fixtures) and independent Reviewer `PASS`; direct Lead test-only implementation.
**Priority:** P0
**Related contract:** section 11.2.

**Rationale:** A final bounded regression must detect an input-order dependency that isolated conflict examples can miss.

**Current behavior:** All batch branches and phase integration are accepted; permutation invariance needs one explicit cross-case acceptance check.

**Expected outcome:** Fixed batches of 2, 3, 4, and 5 enemies yield the same expected authoritative values and ordered event payloads for every permutation of their input collection.

**Scope:** Add one parameterized test method to the existing batch fixture. Reuse the accepted fixture helpers and batch APIs; recreate independent board/run/enemy states per permutation. Cover contested destination, no-swap, the approved chain case, and stale-source behavior across the four small fixtures. Compare final per-ID positions/cadence, health, and typed event payloads with explicit expected values, not only with the first permutation.

**Non-goals:** No production source edits, repairs of failed executor behavior, additional test file, fuzzing framework, canonical hash/replay implementation, performance benchmark, or broad refactor.

**Dependencies:** `M3.8.9`.

**Allowed file area:** Existing `Assets/Tests/EditMode/EnemyBatchTests.cs` only.

**Acceptance criteria:** All permutations of each 2-5 actor fixture pass; winner, waits, source/destination indexes, health, cadence, and event order/payload match the expected contract. Fresh per-permutation state prevents reservation or consumed-intent leakage. Test output identifies the fixture and ID permutation on failure.

**Test plan:** EditMode filter `HallowBlaze.Tests.EditMode.EnemyBatchTests.InputPermutations_PreserveOutcomesAndOrderedEvents`; require parameterized evidence for all four actor counts, with no skips or zero-test pass.

**Save and compatibility impact:** None; isolated in-memory regression only.

**Required handoff:** Actor counts, permutations exercised, expected conflict outcomes, exact test results, and reproducible failing IDs if any. A regression failure is not permission to widen this test-only delegation into implementation repair.

---

## `M3.9` - Readable locked-intent presentation (tracking umbrella)

**Status:** `Done` - accepted 2026-10-13 after the owner explicitly approved M3.9.14 and confirmed that the current result is satisfactory. All implementation/regression children `M3.9.1-13`, production prerequisite `M3.9.P1` and repairs `M3.9.R1-R3` are separately accepted. See [readability evidence and owner acceptance](Validation/M3.9IntentReadability.md).
**Priority:** P0
**Related contract:** sections 10.2, 11, 18, 21.2, and the intent gate in section 22; [accepted Shambler rule](GameDesignContract.md#1131-accepted-shambler-rule).

**Owner acceptance exception:** The owner accepts the current presentation for PoC and closes the manual gate without supplying a formal blind-prediction sample, grayscale capture set, or complete recorded lifecycle smoke. Those missing measurements are waived as blockers for this milestone only; no majority-of-testers or measured manual PASS is claimed. Final graphical polish remains deferred, and later M4.9/M8.8 playtest obligations are unchanged.

**Rationale:** Intent projection, drawing, replay timing, board lifetime, production binding, and human readability are different acceptance problems. A symbol assignment must not also require inventing AI, changing turn ownership, migrating legacy enemies, and running a playtest.

**Current behavior:** `BoardEventPresenter` already registers exact-type ordered handlers and recovers views/HUD from authoritative state. There is no locked-intent projection, symbol renderer, or legend. The current `BoardRuntime` constructs its controller without enemy phase hooks, and legacy enemy content remains intentionally disabled; isolated M3.7/M3.8 acceptance does not itself deliver production enemy composition.

**Expected outcome:** Each active enemy visibly identifies its retained action and fixed target before input. `Move`, conditional `Move`, `Attack`, `Investigate`, and `Wait` have distinct non-color-only symbols. The next plan becomes visible only after its planning and preceding replay are complete. A missed attack remains visible at the announced cell. `Investigate` presentation support does not introduce Listener behavior before its owning ticket.

**Scope:** Execute the children below separately: read-only projection, prototype symbols and targets, shared-cell identity, explicit publication/lifetime, attack replay, legend, one replay-completion hook, presentation integration, production UI binding, regression, and the Lead-owned readability gate.

**Delegation readiness:** Before each implementation child, the Lead supplies one observable effect, the closed file scope, actual accepted M3.7/M3.8 API references, one nearby test/helper, small input -> visible output examples, and the single filter below. Proposed names are not permission to duplicate an equivalent existing operation. Use the existing Presentation Runtime assembly and Unity Test Framework. If a required API, asset, or ownership decision is missing, stop and define a separate bounded prerequisite rather than expanding the child.

**Production readiness boundary:** Before M3.9.11 becomes `Ready`, separately accepted production composition must provide stable board-local enemy IDs, the approved 10/20 Shambler definitions/states, the accepted batch phase hooks on the runtime's sole controller, initial plans before input, and read-only access to retained plans for the active runtime. The Lead must name that accepted prerequisite and its evidence. The M3.9.11 fixture must use that boundary, not replace a private controller through reflection or introduce a second resolver. These UI children do not authorize changes to `BoardRuntime`, `LegacyBoardRuntimeComposer`, `LegacyBoardLayout`, `BoardManager`, or `Enemy.cs` to fill this gap. M3.9 cannot be accepted with only a synthetic fixture or with production enemies still disabled.

**Visual readiness:** The Lead supplies a small prototype symbol sheet, target/source association examples, fixed marker sizes and sorting/depth conventions, and exact existing asset references if needed. The renderer can use simple runtime-owned prototype geometry; no asset generation, prefab/scene mutation, final art, or new package is bundled into drawing. Any required serialized asset work needs its own explicit file allowlist and Unity-aware validation.

**Non-goals:** No AI/noise/cadence/conflict changes, production enemy activation or legacy migration, new domain intent/event, gameplay prediction, multi-turn previews, hidden future randomness, replay/hash framework, final VFX, broad tutorial, new assembly, package/settings change, or persistence work. Presentation never calls a planner, resolves a command again, or mutates board/run/enemy state.

**Dependencies:** Full acceptance of `M3.8` and `M3.6`; the explicit production prerequisite before M3.9.11. An umbrella dependency requires all its children, not partial acceptance.

**Allowed file area:** The exact source/test paths named by M3.9.1-M3.9.13 and the single Lead-owned report in M3.9.14. They are individual allowlists, not permission to edit the full directory. Unity-generated `.meta` companions must be recorded and inspected; never invent GUIDs or replace existing metadata.

**Execution order:** Accept M3.9.1 through M3.9.10 as separate delegations, resolve the production prerequisite before M3.9.11, then accept M3.9.11 through M3.9.13 separately. The Lead performs M3.9.14 after automated gates pass. One writer at a time; independent prerequisites do not authorize simultaneous writers.

**Acceptance criteria:** Every implemented action and the declared player-entry condition remain readable without color or animation; targets and source associations are unambiguous, including shared destinations. Rejection does not refresh/replan; replay does not expose next intents early; terminal/replaced boards cannot publish stale markers. Fixed-cell misses are shown without following the player. Production has visible initial intents before input and a working legend. All fourteen children are accepted, with the human gate closed by the explicit owner exception above rather than measured prediction evidence; screenshots or enum assertions alone do not prove readability.

**Test plan:** Use each child's one focused EditMode/PlayMode filter. Reuse `EnemyIntentProjectionTests`, `EnemyIntentPresentationTests`, and the existing pipeline/ordered/startup fixtures rather than adding a fixture per behavior. Finish with animation-on/off regression and the contract's manual blind-prediction gate. The filters below are planned checks, not claims that tests exist or have passed.

**Save and compatibility impact:** None; display snapshots are disposable presentation data, never a second gameplay owner or save DTO. No profile directory is used by these tests.

**Required handoff:** Link each child's validation/review evidence, retained plan -> symbol/target examples, publication/recovery traces, the accepted production prerequisite, and the readability report. Record the owner exception and actual available evidence without inventing screenshots or prediction counts. The production binding and owner-approved manual gate are complete.

---

## `M3.9.1` - Project a retained intent without computing behavior

**Status:** `Done` - accepted 2026-10-09 after focused Unity EditMode validation (6/6; retained actions, presentation-only examples, and invalid inputs) and independent Reviewer `PASS`. Ordinary move and investigate examples do not expand the domain intent contract.
**Priority:** P0
**Related contract:** sections 11.1, 11.3.1, 18, and 21.2.

**Rationale:** The renderer needs a small read-only input, not access to a planner or mutable enemy state.

**Current behavior:** Accepted M3.7/M3.8 APIs retain intents; there is no detached display projection.

**Expected outcome:** One retained intent maps to immutable source ID/cell, action symbol, exact target when present, and the explicit player-entry condition.

**Scope:** Add the projection value and mapping operation in one source file. Copy accepted intent fields and a supplied authoritative source cell; do not infer a new target from player position, pathfinding, occupancy, or a Transform. Include distinct `Move`, conditional `Move`, `Attack`, `Wait`, and an `Investigate` presentation key. Map `Investigate` from the domain only if the accepted intent contract already supports it; otherwise retain a presentation-only example for future Listener binding. Unsupported domain values fail explicitly rather than becoming `Wait`.

**Non-goals:** No renderer, batch owner, planner call, domain contract expansion, Listener/noise implementation, production wiring, or persistence.

**Dependencies:** `M3.8`, `M3.6`.

**Allowed file area:** Proposed `Assets/Scripts/Presentation/Runtime/EnemyIntentProjection.cs`; proposed `Assets/Tests/EditMode/EnemyIntentProjectionTests.cs`.

**Acceptance criteria:** Source identity, recorded cell/target identity, and condition survive projection unchanged; a rest intent has no invented attack target. Repeated projection is equal and does not advance cadence or mutate any input. Later input/state changes cannot rewrite an already projected value. Invalid/unsupported input has a tested explicit failure.

**Test plan:** EditMode filter `HallowBlaze.Tests.EditMode.EnemyIntentProjectionTests.RetainedIntent_ProjectsWithoutMutation`, parameterized over accepted actions/conditions and invalid input.

**Save and compatibility impact:** None; the value is presentation-only and recreated from retained plans.

**Required handoff:** Mapping table, actual accepted intent API reference, invalid-input behavior, and the boundary between current domain support and future `Investigate` binding.

---

## `M3.9.2` - Draw distinct persistent action symbols

**Status:** `Done` - accepted 2026-10-09; focused PlayMode gate 1/1 passed, independent review PASS. Prototype sheet: arrow for move; arrow with a persistent cross badge for conditional move; cross for attack; magnifier for investigate; parallel pause bars for wait. Fixed 0.6 x 0.6 unit-grid footprint, 0.04 stroke width, Default sorting layer/order 20. Runtime-created geometry only; human readability remains the M3.9.14 gate.
**Priority:** P0
**Related contract:** sections 11.3.1 and 18.

**Rationale:** Different enum values are not evidence that the player sees different symbols.

**Current behavior:** M3.9.1 supplies projection data; no visible action glyph consumes it.

**Expected outcome:** A single view renders five distinguishable prototype states: ordinary movement, conditional movement, attack, investigation, and wait.

**Scope:** Add one runtime-owned symbol view using the Lead's supplied prototype sheet and reusable project rendering conventions. Encode meaning in shape and a persistent conditional badge, not only hue or a timed effect. Render `Investigate` from a presentation fixture without introducing its AI. Use runtime-created test objects and geometry/existing assets; do not modify a prefab or scene.

**Non-goals:** No target placement, batch ownership, UI refresh policy, final art, external asset generation, localization overhaul, or gameplay code.

**Dependencies:** `M3.9.1`.

**Allowed file area:** Proposed `Assets/Scripts/Presentation/Runtime/EnemyIntentView.cs`; proposed `Assets/Tests/PlayMode/EnemyIntentPresentationTests.cs`.

**Acceptance criteria:** All five shapes/badge combinations differ visibly when given the same color; each remains drawn with animation disabled and does not resize when its action changes. The conditional marker is present before any command, not only on impact. Tests inspect active rendered elements/geometry, not just a symbol enum; screenshots remain part of the later human gate.

**Test plan:** PlayMode filter `HallowBlaze.Tests.PlayMode.EnemyIntentPresentationTests.Symbols_AreDistinctWithoutColorOrAnimation`.

**Save and compatibility impact:** None; view objects are transient and presentation-owned.

**Required handoff:** Symbol -> visible shape/badge table, fixed dimensions, actual render assertions, and screenshot capture points for M3.9.14.

---

## `M3.9.3` - Anchor one symbol to its recorded grid target

**Status:** `Done` - accepted 2026-10-09; focused target placement 10/10 passed, fresh PlayMode fixture 11/11 passed, independent review PASS. Unit grid X/Y maps directly to world X/Y, as in BoardEventPresenter. Marker Z is -0.1; glyph/source/connector use Default sorting layer/order 20. Source cue and connector use copied cells; wait remains at its source.
**Priority:** P0
**Related contract:** sections 11.1, 11.3.1, and 18.

**Rationale:** Correct action art is insufficient when the threatened or destination cell is ambiguous.

**Current behavior:** M3.9.2 renders action meaning without a tested board target association.

**Expected outcome:** One enemy's marker/connector identifies the supplied source and exact locked target cell in the current grid-to-world convention.

**Scope:** Extend the existing view with source/target placement using projected grid coordinates and the supplied sorting/depth conventions. Reuse the current unit-grid position convention from `BoardEventPresenter`; do not introduce a new grid transform abstraction. Keep `Wait` associated with its source and conditional movement associated with the same fixed destination as its attack condition.

**Non-goals:** No batch collision layout, following the player/Transform, occupancy prediction, retargeting, AI, or refresh timing.

**Dependencies:** `M3.9.2`.

**Allowed file area:** Existing `Assets/Scripts/Presentation/Runtime/EnemyIntentView.cs`; existing `Assets/Tests/PlayMode/EnemyIntentPresentationTests.cs`.

**Acceptance criteria:** Four cardinal targets and board-edge cells map to the exact recorded cell; no diagonal or replacement cell is invented. A moved player or interpolating enemy view does not move the locked target. Target glyphs remain visible within the camera/board-edge fixture, and placement does not modify authoritative positions.

**Test plan:** PlayMode filter `HallowBlaze.Tests.PlayMode.EnemyIntentPresentationTests.TargetMarker_UsesRecordedGridCell`, parameterized for directions, edges, and `Wait`.

**Save and compatibility impact:** None; coordinates are disposable display values.

**Required handoff:** Source/target placement examples, sorting/depth values, and evidence that player/view movement cannot retarget the marker.

---

## `M3.9.4` - Preserve source identity at a shared target

**Status:** `Done` - accepted 2026-10-09; shared-target PlayMode 3/3 passed across 150 input permutations, full presentation fixture 14/14 passed, independent review PASS. Shared-target prototype: two to four sources around (3,3), plus an unrelated source at (6,6) targeting (6,7). Source North/East/South/West maps to fixed NE/SE/SW/NW glyph slots at +/-0.23 within the recorded cell, using constant 0.5 glyph scale. Links retain source identity without initiative prediction; the root always stays at the exact target.
**Priority:** P0
**Related contract:** sections 11.2 and 18.

**Rationale:** Several correctly drawn arrows can still become one unreadable mark on a contested cell.

**Current behavior:** Single-enemy target placement is accepted; overlapping source associations are unverified.

**Expected outcome:** Markers for several enemies sharing one destination retain distinguishable links to their own sources without changing the target cell.

**Scope:** Extend only the view's small presentation layout using the Lead's shared-cell examples. Stable offsets/connector endpoints may separate glyphs within the recorded cell; they must not imply another gameplay destination. Cover two to four orthogonally adjacent contenders and an unrelated fifth enemy, not five impossible orthogonal contenders. Do not compute or display a new initiative winner prediction.

**Non-goals:** No reservation/initiative logic, label-heavy tutorial, view pooling, batch planner, authoritative-state change, or camera redesign.

**Dependencies:** `M3.9.3`.

**Allowed file area:** Existing `Assets/Scripts/Presentation/Runtime/EnemyIntentView.cs`; existing `Assets/Tests/PlayMode/EnemyIntentPresentationTests.cs`.

**Acceptance criteria:** Each marker remains attributable to its `EntityId`/source with color removed; layouts retain the exact common target and stable dimensions. Permuting marker input does not arbitrarily swap source associations. The fifth unrelated marker does not overlap the contested group in the supplied fixture.

**Test plan:** PlayMode filter `HallowBlaze.Tests.PlayMode.EnemyIntentPresentationTests.SharedTarget_PreservesSourceAssociations`.

**Save and compatibility impact:** None; offsets are cosmetic and are never fed back into grid state.

**Required handoff:** Shared-target before/after layout, source association assertions, and a screenshot fixture for the human gate.

---

## `M3.9.5` - Publish one detached locked-intent display batch

**Status:** `Done` - accepted 2026-10-09; publication PlayMode 9/9 passed, independent review PASS. Explicit publication borrows BoardState and retained Shambler states only to copy source cells/intents, reuses EnemyInitiativeOrder, and prepares a hidden complete batch before replacement. Owned markers and detached projections do not poll domain state or plan.
**Priority:** P0
**Related contract:** sections 10.2, 11.1, and 18.

**Rationale:** A presenter must display the retained batch rather than continuously reading mutable state during a turn.

**Current behavior:** Projection and views are accepted; no owner publishes a complete display batch.

**Expected outcome:** One explicit publication replaces the current markers from a detached retained-plan snapshot, with no partial frame or automatic replan.

**Scope:** Add a thin presenter that composes the accepted projection/view operations, keyed by board-local ID. Accept a read-only retained-plan source or supplied batch and explicit publication calls. Capture source cells at publication, build/validate the whole projection before replacing the previous display, and reuse existing stable ordering. Test callers control publication here; automatic controller/replay integration belongs to M3.9.11.

**Non-goals:** No polling in `Update`, direct planner call, new enemy state store, production runtime API, controller change, replay hook, pooling framework, or legend.

**Dependencies:** `M3.9.4`.

**Allowed file area:** Proposed `Assets/Scripts/Presentation/Runtime/EnemyIntentPresenter.cs`; existing `Assets/Tests/PlayMode/EnemyIntentPresentationTests.cs`.

**Acceptance criteria:** Initial publication shows the complete supplied batch; later domain changes do not alter displayed intent until another explicit publication. Duplicate/malformed input cannot leave a partially replaced batch. Publication never mutates board/run/cadence, and markers contain the original targets/conditions rather than inferred replacements.

**Test plan:** PlayMode filter `HallowBlaze.Tests.PlayMode.EnemyIntentPresentationTests.Publication_ReplacesOnlyCompleteDetachedBatch`.

**Save and compatibility impact:** None; the snapshot is a temporary display of authoritative plans, not persisted gameplay state.

**Required handoff:** Read-only input contract, explicit publication trace, malformed-batch behavior, and owned versus borrowed view/state references.

---

## `M3.9.6` - Clear markers at the owning board lifetime boundary

**Status:** `Done` - accepted 2026-10-09; lifetime PlayMode 1/1 passed, full presentation fixture 24/24 passed, independent review PASS. One-time Bind uses exact BoardState identity and an explicit active-board provider. Clear permits a fresh publication only during the same lifetime; Dispose and stale publication permanently close the owner. Markers/materials are owned, while runtime, domain state, and source views remain borrowed.
**Priority:** P0
**Related contract:** sections 11.1, 18, and 21.2.

**Rationale:** Board-local IDs can recur on another board; an old presenter must never publish into the new board.

**Current behavior:** M3.9.5 owns one published batch; disposal, source removal, and replacement are not yet accepted.

**Expected outcome:** Removing a source at the next explicit refresh or ending/replacing a board removes its owned markers, and stale publication is rejected.

**Scope:** Add idempotent clear/dispose and active-board identity/lifetime guarding to the existing presenter. A new complete publication removes markers absent from its authoritative batch. Clear on explicit terminal/disposal ownership; an old async caller cannot republish after replacement, including when IDs match. Keep borrowed runtime/enemy views intact.

**Non-goals:** No scene polling, session persistence, controller/AI changes, global registry, replay recovery integration, or automatic per-frame source checks.

**Dependencies:** `M3.9.5`.

**Allowed file area:** Existing `Assets/Scripts/Presentation/Runtime/EnemyIntentPresenter.cs`; existing `Assets/Tests/PlayMode/EnemyIntentPresentationTests.cs`.

**Acceptance criteria:** Refresh removes stale source markers; repeated clear/dispose is harmless; terminal/old-board calls cannot resurrect symbols. A new board with reused IDs has only its own markers. Disposing the presenter destroys only its owned UI objects and does not dispose borrowed runtime/views or mutate domain state.

**Test plan:** PlayMode filter `HallowBlaze.Tests.PlayMode.EnemyIntentPresentationTests.BoardLifetime_ClearsAndRejectsStalePublication`.

**Save and compatibility impact:** None; lifecycle handling does not touch player persistence.

**Required handoff:** Removal/replacement/disposal trace, stale-call outcome, and object ownership assertions.

---

## `M3.9.7` - Replay one fixed-cell attack outcome

**Status:** `Done` - accepted 2026-10-09; focused PlayMode 1/1 passed across 14 hit/miss/failure traces, independent review PASS. Prototype hit/miss feedback uses a white cross or empty ring at the exact event cell, with an authoritative-source link. Pulse animation affects time/scale only; outcome geometry persists without animation. The helper forwards the original event and current HUD values, never health deltas.
**Priority:** P0
**Related contract:** sections 11.3.1, 18, and 21.2.

**Rationale:** A planned miss must still be visible as an attack on the announced cell, not disappear or follow the escaped player.

**Current behavior:** M3.7 supplies the accepted attack-result event; ordered presentation has no handler for it.

**Expected outcome:** One reusable handler shows the recorded source/cell and hit-or-miss outcome without movement or a second damage application.

**Scope:** Add a small presentation handler for the actual accepted M3.7 attack event, using registered views and its immutable event payload. Reuse existing animation/cancellation conventions and current-value HUD refresh rather than health deltas. The animation-disabled path still emits distinguishable hit/miss feedback at the recorded cell. Register the handler directly in isolated tests; production presenter registration belongs to M3.9.8.

**Non-goals:** No new domain event, damage computation/application, following the player, substitute target, gameplay movement, final combat VFX, next-intent publication, or production registration.

**Dependencies:** `M3.9.6`.

**Allowed file area:** Proposed `Assets/Scripts/Presentation/Runtime/EnemyAttackPresenter.cs`; existing `Assets/Tests/PlayMode/OrderedBoardPresentationTests.cs`.

**Acceptance criteria:** Both 10/20 hit variants and a zero-damage miss reproduce the actual recorded outcome; the source stays in its authoritative cell and an escaped/replacement player is not followed. Animation on/off preserves event order and health; missing views or cancellation use the existing controlled dispatcher diagnostic/recovery, not another resolution.

**Test plan:** PlayMode filter `HallowBlaze.Tests.PlayMode.OrderedBoardPresentationTests.EnemyAttackReplay_UsesRecordedOutcomeWithoutGameplayMutation`.

**Save and compatibility impact:** None; the handler only reads event/current-state values and owns transient effects.

**Required handoff:** Hit/miss feedback trace, event cell versus current player cell, unchanged authoritative health/position, and diagnostic/cancellation evidence.

---

## `M3.9.8` - Register accepted attack replay in the board presenter

**Status:** `Done` - accepted 2026-10-09; focused registration PlayMode 1/1 passed, full ordered presentation fixture 16/16 passed, independent review PASS. BoardEventPresenter owns one accepted EnemyAttackPresenter and one exact-type event registration, forwarding animation settings and current HUD/feedback. Domain enemy composition and activation remain separate prerequisites.
**Priority:** P0
**Related contract:** sections 10.2 and 21.2.

**Rationale:** Adding a verified handler to the existing dispatcher is a separate effect from designing its visuals.

**Current behavior:** M3.9.7 accepts the handler in isolation; `BoardEventPresenter` still does not register the enemy event.

**Expected outcome:** The normal board presenter accepts the existing attack event at its resolver-ordered position instead of treating it as unknown.

**Scope:** Compose/register the accepted helper once in `BoardEventPresenter`, forwarding the existing animation setting, HUD, feedback, cancellation, and recovery ownership. Preserve existing movement/resource/terminal handler registrations and public behavior. Use existing ordered presentation fixtures; do not attach intent UI or enable enemies in this child.

**Non-goals:** No handler redesign, coordinator/resolver modification, intent publication, domain composition, legacy activation, or `GameManager` wiring.

**Dependencies:** `M3.9.7`.

**Allowed file area:** Existing `Assets/Scripts/Presentation/Runtime/BoardEventPresenter.cs`; existing `Assets/Tests/PlayMode/OrderedBoardPresentationTests.cs`.

**Acceptance criteria:** A move/cost/attack/terminal sequence replays once in original order with the terminal sink last. Existing attack events are registered exactly once; truly unknown events still diagnose/recover as before. No extra health change, command, or turn is introduced.

**Test plan:** PlayMode filter `HallowBlaze.Tests.PlayMode.OrderedBoardPresentationTests.RegisteredEnemyAttack_PreservesOrderedReplayAndTerminalSink`.

**Save and compatibility impact:** None; event handling does not alter save contracts.

**Required handoff:** Registry ownership and full ordered trace, with confirmation that enemy domain/runtime composition remains a separate prerequisite.

---

## `M3.9.9` - Provide a matching accessible intent legend

**Status:** `Done` - accepted 2026-10-09; legend PlayMode 1/1 passed for desktop/narrow and explicit resize, independent review PASS. English prototype labels follow the existing atlas UI. Legend glyphs bake the accepted renderer geometry into Canvas meshes; the labeled Enemy intents control only toggles visibility. Desktop fixture 1280x720 protects (20,20,860,680); narrow fixture 360x640 protects (12,480,336,148). Fixed 74-pixel rows, 48-pixel glyphs, wrapped 14-point text; no production attachment.
**Priority:** P0
**Related contract:** sections 11.3.1 and 18.

**Rationale:** The declared conditional action needs an available explanation using the same visible symbols, not a hidden surprise.

**Current behavior:** Symbols and targets are accepted; no reusable legend explains their meanings.

**Expected outcome:** A small informational legend presents the same glyphs and explains movement, attack-on-player-entry, fixed-cell attack/miss, investigation, and wait.

**Scope:** Add one runtime-owned legend view using the accepted symbol operations and the Lead's concise player-facing wording/localization convention. Supply an accessible labeled control and explicit show/hide operations; do not bind a new gameplay key or create commands. Keep fixed responsive bounds and keep the inspected board visible. `Investigate` explains a symbol without claiming Listener AI is already active. Production attachment belongs to M3.9.12.

**Non-goals:** No general tutorial, new language policy, planner/prediction, input-source redesign, gameplay modal action, serialized scene/prefab, or production attachment.

**Dependencies:** `M3.9.2`, `M3.9.3`.

**Allowed file area:** Proposed `Assets/Scripts/Presentation/Runtime/EnemyIntentLegend.cs`; existing `Assets/Tests/PlayMode/EnemyIntentPresentationTests.cs`.

**Acceptance criteria:** Legend glyphs match the renderer; conditional movement is distinguished from ordinary movement and attack, and a miss does not promise a new target. Show/hide never invokes the resolver or changes resources/cadence. Supplied desktop/narrow viewport fixtures contain all text and controls without covering the required inspected cells or producing orphaned objects after disposal.

**Test plan:** PlayMode filter `HallowBlaze.Tests.PlayMode.EnemyIntentPresentationTests.Legend_MatchesSymbolsWithoutSubmittingCommands`.

**Save and compatibility impact:** None; visibility is transient UI state.

**Required handoff:** Symbol/wording table, accessible control identity, viewport bounds evidence, and the explicit production-attachment operation.

---

## `M3.9.10` - Expose one post-replay completion boundary

**Status:** `Done` - accepted 2026-10-09; completion EditMode 1/1 passed across six traces, full coordinator fixture 31/31 passed, independent review PASS. Optional completion callback observes the original accepted result after replay/recovery while the presentation gate is still held. Admission/rejection/pre-resolution cancellation do not notify; disposed owners suppress late completion. Callback failures use existing recovery without another resolver invocation.
**Priority:** P0
**Related contract:** sections 10.2 and 21.2.

**Rationale:** Domain phase 8 completes before animations; publishing its plans immediately would expose the next turn during replay of the current one.

**Current behavior:** `CommandPresentationCoordinator` resolves synchronously, replays the result, and releases the gate, but exposes no completion notification to a retained-intent display owner.

**Expected outcome:** A presentation-only completion callback can observe the sole accepted result after replay/recovery and before submission ownership is released.

**Scope:** Add one optional completion hook to the existing coordinator, preserving existing callers. Invoke it once for an accepted result after replay succeeds or finishes controlled recovery, while the gate still blocks submission. Rejected/blocked/no-command/pre-resolution canceled paths do not publish completion. Callback failure must use existing diagnostics/recovery without another resolver call and still release the gate in `finally`. A disposed coordinator cannot notify an old UI owner.

**Non-goals:** No intent renderer/source, new phase, planner call, domain event, extra resolution, input-binding change, or `BoardEventPresenter` integration.

**Dependencies:** `M3.9.8`, `M3.6`.

**Allowed file area:** Existing `Assets/Scripts/Presentation/Runtime/CommandPresentationPipeline.cs`; existing `Assets/Tests/EditMode/CommandPresentationPipelineTests.cs`.

**Acceptance criteria:** Held replay proves the callback does not run early; completion runs once with the original result and a still-held gate. Rejection/admission failures do not invoke it. Recovery/callback failure never resolve again or strand submission ownership, and disposal suppresses a late callback. Existing callers retain their admission/rejection behavior.

**Test plan:** EditMode filter `HallowBlaze.Tests.EditMode.CommandPresentationPipelineTests.CompletionHook_RunsOnceAfterReplayBeforeGateRelease`.

**Save and compatibility impact:** None; the hook is transient presentation coordination, not a gameplay event or save contributor.

**Required handoff:** Resolve -> replay/recovery -> callback -> gate-release traces, invocation counts, and disposed/failing callback outcomes.

---

## `M3.9.P1` - Compose production Shambler states on the sole runtime controller

**Status:** `Done` - accepted 2026-10-11 after direct Lead implementation without a Developer agent. Focused composition and production startup each passed 1/1; composition regression 16/16, startup 6/6, legacy authority 12/12 passed. Scope and compilation gates passed; independent Reviewer PASS. The production runtime has explicit 10/20 HP states, initial retained plans and accepted batch phases on its sole controller, plus a structurally read-only roster.
**Priority:** P0
**Related contract:** sections 10.2, 11.1, 11.2, and 11.3.1.

**Rationale:** The accepted batch adapter needs production-owned states and a retained-plan source before the intent UI can bind to real enemies.

**Current behavior:** The legacy catalog maps enemy actors, but composition creates no Shambler states and constructs the runtime controller without enemy phase handlers. Legacy enemy artwork has no active AI.

**Expected outcome:** Generated Enemy1/Enemy2 views have deterministic board-local IDs, explicit 10/20 HP definitions, fresh active states, and initial locked plans before input. One runtime controller executes the accepted batch phases; presentation can read retained states without a second resolver or planning call.

**Scope:** Capture validated variant data in legacy descriptors, compose one state per mapped enemy, attach `EnemyBatchTurnPhases` to the runtime's sole controller, and initialize plans before runtime publication. Expose a read-only roster for the active runtime and release its ownership on disposal. Reuse existing generator identity sorting, accepted AI/cadence, and startup failure handling.

**Non-goals:** No AI or initiative redesign, new archetype, phase-order change, second controller, reflection-based controller replacement, intent UI attachment, scene/prefab/settings/package changes, or save-format changes. Legacy `Enemy` remains inert artwork, never a parallel gameplay owner.

**Dependencies:** `M3.6`, `M3.7`, `M3.8.9`; owner approval of the production prerequisite.

**Allowed file area:** Existing `Assets/Scripts/Presentation/Runtime/LegacyBoardLayout.cs`, `Assets/Scripts/Presentation/Runtime/LegacyBoardRuntimeComposer.cs`, `Assets/Scripts/Presentation/Runtime/BoardRuntime.cs`, `Assets/Scripts/BoardManager.cs`, `Assets/Tests/EditMode/BoardRuntimeCompositionTests.cs`, and `Assets/Tests/PlayMode/BoardRuntimeStartupTests.cs`; the existing enemy-authority fixture in `Assets/Tests/PlayMode/PlayModeInfrastructureTests.cs` must supply explicit damage and expect the accepted domain conditional attack instead of no enemy phase. Lead-owned status/card edits remain in this roadmap. No new asset or metadata is required.

**Acceptance criteria:** Both variants receive IDs independent of descriptor order and Unity instance identity; initiative is ascending ID, not a separate mutable queue. Initial planning changes neither run resources nor cadence and precedes input. Accepted commands execute one retained batch and one existing cost; rejected/terminal commands do not advance enemies. Missing/unsupported variant data fails startup with a stable diagnostic rather than silently choosing damage. The roster cannot be structurally modified by callers, and disposed/replaced runtimes release old ownership while borrowed views survive. Production startup uses the same composition boundary and no legacy enemy AI.

**Test plan:** EditMode filter `HallowBlaze.Tests.EditMode.BoardRuntimeCompositionTests.Compose_EnemyBatchHasStableIdsInitialPlansAndOneController`; run the composition fixture regression and PlayMode filter `HallowBlaze.Tests.PlayMode.BoardRuntimeStartupTests.ProductionEnemyBatch_InitializesBeforeInputAndUsesSoleController` with isolated persistence.

**Save and compatibility impact:** None; definitions, IDs, cadence, and retained plans are reconstructed for each board. Preserve enemy-free callers and existing run/profile formats.

---

## `M3.9.11` - Bind publication to setup and replay completion

**Status:** `Done` - accepted 2026-10-11 after direct Lead implementation without Developer. Focused replay-boundary PlayMode check passed 1/1 across success, cancellation, unknown-event recovery, terminal and disposal; full intent presentation 26/26 and ordered presentation 16/16 passed, with compilation, scope and diff checks passing. Independent Reviewer PASS completed after the invocation blocker was resolved; the reviewed code matches the mechanically validated candidate. Optional setup/recovery/completion publication preserves the displayed batch during replay, deduplicates unchanged retained plans and closes terminal/disposed display lifetimes. Production prerequisite `M3.9.P1` is separately accepted; `BoardRuntime.Enemies` supplies retained states and its sole controller uses the accepted batch adapter with initial plans before publication. No controller replacement, additional resolver or agent-configuration change was introduced.
**Priority:** P0
**Related contract:** sections 10.2, 11.1, 11.3.1, and 18.

**Rationale:** Verified symbols and a completion hook still need one explicit owner for their refresh/recovery timing.

**Current behavior:** M3.9.5/M3.9.6 support explicit safe publication; M3.9.10 supplies the post-replay boundary.

**Expected outcome:** Initial plans are shown before Setup release; displayed targets remain locked during replay, and the accepted next batch is published before the next input.

**Scope:** Compose the accepted intent presenter/read-only plan source in `BoardEventPresenter` using the existing setup synchronization, completion callback, and recovery sink. Make attachment optional for existing callers. Recovery resynchronizes from authoritative retained state without planning or duplicate publication; terminal/disposed owners clear instead of showing an obsolete next plan. Test composition with the accepted batch phase adapter on the runtime's sole controller through the separately accepted production prerequisite; no private-field replacement or second resolver is allowed. That prerequisite must be accepted and named before this child becomes `Ready`.

**Non-goals:** No coordinator/renderer redesign, phase-order change, domain runtime composition API, production enemy activation, legacy migration, or `GameManager` attachment.

**Dependencies:** `M3.9.6`, `M3.9.10`, `M3.8.9`; separately accepted production enemy composition as required by the umbrella's readiness boundary.

**Allowed file area:** Existing `Assets/Scripts/Presentation/Runtime/BoardEventPresenter.cs`; existing `Assets/Tests/PlayMode/EnemyIntentPresentationTests.cs`.

**Acceptance criteria:** Initial publication precedes input; held movement replay retains the old target/condition even though phase 8 has calculated the next batch. Success publishes once before unlock; rejected commands preserve the displayed batch. Cancellation/unknown-event recovery produces a consistent current display without another turn, and terminal/disposal prevents stale publication. Pause/resume does not advance AI or invent a new plan.

**Test plan:** PlayMode filter `HallowBlaze.Tests.PlayMode.EnemyIntentPresentationTests.ReplayBoundary_PreservesLockedDisplayUntilNextPublication`.

**Save and compatibility impact:** None; recovery reads existing state and never persists a display snapshot.

**Required handoff:** Initial/rejected/accepted/recovery/terminal refresh traces, held-replay marker values, and proof that publication/recovery never calls planning.

---

## `M3.9.12` - Attach accepted intent UI to the production board owner

**Status:** `Done` - accepted 2026-10-11 after direct Lead implementation without Developer and independent Reviewer PASS. Production prerequisite `M3.9.P1` and replay-boundary `M3.9.11` are separately accepted. `GameManager` attaches one intent display and legend before Setup release using the existing retained-plan source and sole coordinator, clears disabled UI, republishes unchanged plans on resume, and disposes UI/listeners before terminal or replacement publication. Unsupported/overlapping legend layouts preserve diagnostics and block input. Focused production startup 1/1, full startup 7/7, command-path 12/12 and pause 11/11 passed with isolated persistence, compilation and scope checks. No domain runtime, generator, scene, prefab, input-source or save-format changes were introduced; manual readability remains `M3.9.14`.
**Priority:** P0
**Related contract:** sections 11.1, 11.3.1, 18, and 21.5.

**Rationale:** A fixture-only display does not let a player inspect production enemies before choosing a command.

**Current behavior:** The reusable intent presenter, legend, and replay boundary are accepted in isolation; production has not attached them.

**Expected outcome:** `GameManager` attaches one board-owned intent display and legend to the already accepted enemy-enabled runtime, before gameplay input becomes available.

**Scope:** Add only composition/lifetime calls using the already accepted read-only enemy-plan source and presentation APIs. Borrow existing stable ID/view bindings; do not discover enemies by hierarchy order or recompute intent. Attach before Setup release, route disable/terminal/board replacement through accepted UI lifetime operations, and dispose old UI before publishing a new board. Use isolated persistence in the existing startup fixture. Do not enable this child until the umbrella's production prerequisite is accepted and named in its handoff.

**Non-goals:** No enabling/remapping legacy enemies, definition extraction, creation of domain states/hooks, modifications to `BoardRuntime`/composer/catalog/generator, UI redesign, scene/prefab mutation, new input source, or profile-format change.

**Dependencies:** `M3.9.8`, `M3.9.9`, `M3.9.11`; separately accepted production enemy composition is a mandatory readiness gate, not an assumed existing API.

**Allowed file area:** Existing `Assets/Scripts/GameManager.cs`; existing `Assets/Tests/PlayMode/BoardRuntimeStartupTests.cs`.

**Acceptance criteria:** An enemy-enabled production startup fixture has one visible marker per live enemy and the correct initial condition before input. An accepted turn uses the sole existing coordinator; rejection/pause/legend operations add no turn or cost. Replacement/terminal cleanup leaves no old markers/legend callbacks, even with reused IDs; UI failures preserve diagnostics and block unsafe startup rather than opening input with missing required intent information.

**Test plan:** PlayMode filter `HallowBlaze.Tests.PlayMode.BoardRuntimeStartupTests.ProductionIntents_AppearBeforeInputAndRespectBoardLifetime`; the final manual production smoke remains M3.9.14.

**Save and compatibility impact:** No save changes; tests use an isolated temporary save root and restore existing fixture overrides.

**Required handoff:** Accepted production prerequisite ID/evidence, exact source/attachment APIs, setup ordering, single-coordinator counts, and board replacement/terminal cleanup trace. A missing source/hook is a blocker, not permission to migrate enemies here.

---

## `M3.9.13` - Conditional-intent and animation-parity regression

**Status:** `Done` - accepted 2026-10-11 after direct Lead test-only implementation without Developer and independent Reviewer PASS. Focused animation parity passed 2/2 parameterized cases with all twelve scenario/mode traces; the shared intent fixture passed 28/28 with compilation and scope checks. Fresh production-composed states cover empty target movement, same-cell conditional hit, different-cell no-retarget movement, fixed-cell miss, adjacent rest and shared-target blocking. Both modes assert explicit visible targets/conditions, ordered payloads, one accepted cost, free rejection, health/food/HUD, source positions, cadence and next display; animated replay retains the old markers. No production repair or new fixture was introduced. Manual production/readability evidence remains `M3.9.14`.
**Priority:** P0
**Related contract:** sections 11.3.1, 18, and 22.

**Rationale:** A final narrow regression must tie pre-input information to real resolved outcomes, not merely test glyph selection.

**Current behavior:** Presentation primitives and production attachment are accepted; cross-case announced-versus-executed parity needs one explicit check.

**Expected outcome:** Fixed Shambler scenarios produce the announced outcome and identical final marker/view/HUD state with animations enabled or disabled.

**Scope:** Add one parameterized test to the shared intent fixture using accepted domain batch/controller and presentation helpers. Recreate state for each scenario/mode. Cover empty locked destination -> move; same-cell player entry -> attack without movement; different adjacent player cell -> no retarget; planned attack -> fixed-cell zero-damage miss; rest beside player -> `Wait`; and a blocked/shared destination retaining the announced target until execution. Verify visible pre-input condition and ordered outcome payloads, not only end-state enums.

**Non-goals:** No production source edits, repair of failed behavior, new fixture, AI/conflict changes, screenshot automation framework, benchmark, or replay/hash work.

**Dependencies:** `M3.9.12`.

**Allowed file area:** Existing `Assets/Tests/PlayMode/EnemyIntentPresentationTests.cs` only.

**Acceptance criteria:** Every scenario passes in both animation modes with explicit expected targets, health, source position, cadence, feedback, ordered events, and final next/rest display. Holding animated replay cannot change the displayed locked target early. Each accepted action consumes one existing cost; rejected control cases consume none. Failures identify scenario, source IDs, and animation mode.

**Test plan:** PlayMode filter `HallowBlaze.Tests.PlayMode.EnemyIntentPresentationTests.AnnouncedConditionalOutcomes_HaveAnimationParity`; require all parameterized cases, no skips or zero-test pass.

**Save and compatibility impact:** None; isolated test state only.

**Required handoff:** Scenario -> announced target/condition -> actual event -> next display table and exact test counts/results. A failure does not authorize implementation repairs inside this test-only delegation.

---

## `M3.9.R1` - Repair production legend startup layout

**Status:** `Done` - accepted 2026-10-12 after direct Lead implementation without Developer and independent Reviewer PASS. The owner's `New Game` startup failure is covered by a regression: adaptive legend placement and temporary camera-space reservation release `Day: 1` without obscuring board pixels. Pointer/wheel/drag access and camera restoration are verified; manual readability remains blocked pending fresh evidence.

**Scope:** Adapt `EnemyIntentLegend` to a free side/top/bottom margin with wrapped rows and scrollable content. When an orthographic board leaves no readable margin, `GameManager` temporarily reserves camera viewport space and fits all board bounds, restoring the borrowed camera on UI disposal. Apply the same fallback on viewport resize. Keep impossible layouts diagnostic and input-blocked; do not persist camera or scene changes.

**Allowed file area:** `Assets/Scripts/Presentation/Runtime/EnemyIntentLegend.cs`, `Assets/Scripts/GameManager.cs`, existing `EnemyIntentPresentationTests.cs` and `BoardRuntimeStartupTests.cs`; Lead status and the existing readability report only.

**Acceptance criteria:** Production camera framing releases the Day 1 overlay, initial input admits one command/cost, legend/control do not cover board pixels, wrapped meanings remain accessible and old camera settings return on disposal. Unsupported/impossible layouts still block startup. No gameplay, scene, prefab, package or save-format changes.

**Validation:** The focused layout test first reproduced the exact overlap exception in the connected Editor. Repaired layout passed 1/1 at 1142x684, 1280x720 and 1920x1080, including actual EventSystem raycast, wheel/drag access to the last symbol and initial top position. Isolated Day 1 startup passed 1/1 at 640x480, including transition release and camera restoration. Final intent fixture 29/29, final startup fixture 8/8 and command path 12/12 passed. Independent Reviewer PASS followed correction of the pointer target; camera resize guards were independently rechecked. Live-runner initialization scenes were backed up with SHA-256 and removed with their metadata; ProjectSettings content was verified identical to HEAD, not restored.

**Readability impact:** This repair does not establish human comprehension. At repair acceptance, fresh production smoke and human prediction evidence were still required; the owner subsequently closed `M3.9.14` for PoC on 2026-10-13 under its explicit exception.

---

## `M3.9.R2` - Render intent markers above production board layers

**Status:** `Done` - accepted 2026-10-12 after direct Lead implementation without Developer and independent Reviewer PASS. All intent geometry uses the existing Units sorting layer with order 20, above production floor and ordinary actor sprites. The reviewed code matches the graphics-validated candidate; no gameplay or project-layer configuration was changed.

**Scope:** Assign all intent glyph, badge, source cue and source link renderers to the existing `Units` sorting layer with order 20, above ordinary actor sprites. Add a real camera-pixel regression to the existing intent fixture; preserve action geometry, publication timing and gameplay state.

**Allowed file area:** `Assets/Scripts/Presentation/Runtime/EnemyIntentView.cs`, existing `Assets/Tests/PlayMode/EnemyIntentPresentationTests.cs`; Lead status and the existing readability report only.

**Acceptance criteria:** Every supported symbol, the conditional badge and source associations produce visible pixels over opaque artwork using the production Floor/Units layers. A board-only control must not satisfy the pixel check. No scene, prefab, layer configuration, planner, resolver, save or legend changes.

**Validation:** `Markers_RenderAboveProductionBoardLayers` first failed with zero visible Move pixels, then passed 1/1 after the sorting-layer repair. Graphics-enabled Unity validation verifies all five distinct rendered glyphs, the conditional badge and source cue, with a negative board-only control. Full intent fixture 30/30 and startup fixture 8/8 passed; independent Reviewer PASS completed. This test requires a graphics device and must not run with `-nographics`.

**Readability impact:** Pixel visibility is mechanical evidence, not human comprehension. `M3.9.14` was still blocked at repair acceptance; the owner subsequently closed it for PoC on 2026-10-13 without a measured prediction claim.

---

## `M3.9.R3` - Hide intent UI during the day transition

**Status:** `Done` - accepted 2026-10-12 after direct Lead implementation without Developer and independent Reviewer PASS. The whole intent UI stays hidden during the day transition while initial retained projections remain prepared. The regression covers re-enable during setup, automatic no-enemy Day 1 release and board replacement without additional command or resource effects.

**Scope:** Keep the entire intent UI owner inactive during board setup/day transition. Prepare initial retained plans and glyphs while hidden, reveal markers and legend when the existing transition releases Setup, and preserve hidden state when the manager is re-enabled during setup. Keep ordinary pause visibility and all existing command, cadence, publication and cost semantics.

**Allowed file area:** `Assets/Scripts/GameManager.cs`, existing `Assets/Tests/PlayMode/BoardRuntimeStartupTests.cs`; Lead status in this roadmap and qualitative owner feedback/repair evidence in `Docs/Validation/M3.9IntentReadability.md` only.

**Acceptance criteria:** Legend canvas, control and world markers are hidden while the day transition is active. Initial retained projections remain prepared, no hidden setup action consumes a turn/resource or advances cadence, and UI is visible before gameplay input is admitted. Re-enable during setup and board replacement cannot expose it early. Automatic Day 1 transition release works even with no enemies. No planner, renderer geometry, scene, prefab, package, save or art changes.

**Validation:** The focused production startup regression first failed with visible markers during setup, then passed 1/1 after the owner-visibility repair and fixture lookups that distinguish the current owner from deferred-destruction children. Full startup fixture 8/8 includes automatic Day 1 release and hidden/revealed enemy markers; pause fixture 11/11 passed. Tests use isolated persistence roots and fresh Unity XML. Independent Reviewer PASS completed without findings.

**Readability impact:** The owner's qualitative assessment establishes functional PoC sufficiency for the two observed symbols, not a blind-prediction/grayscale PASS. Visual redesign remains deferred to the final graphical phase. The owner subsequently approved `M3.9.14` on 2026-10-13 under the explicit PoC acceptance exception.

---

## `M3.9.14` - Lead-owned intent readability gate

**Status:** `Done` - accepted 2026-10-13 by explicit owner approval of this gate and confirmation that the current result is satisfactory. Repairs `M3.9.R1-R3` are separately accepted. The [Lead-owned report](Validation/M3.9IntentReadability.md) records owner-reported PoC acceptance, not a new agent-run smoke or measured majority-of-testers PASS. Formal prediction participants and recorded pre-outcome responses remain zero.
**Priority:** P0
**Related contract:** sections 18 and the intent gate in section 22.

**Rationale:** Automated geometry and event assertions cannot establish that players understand the information before acting.

**Current behavior:** M3.9.13 and the accepted repairs supply mechanical evidence. Earlier owner feedback confirmed visibility and qualitative PoC readability of Conditional Move and Wait. The owner now approves the milestone as a whole; no additional capture settings, formal predictions, or complete lifecycle-smoke checklist were supplied. Final graphical polish remains deferred at the owner's request.

**Expected outcome:** Record the owner's PoC acceptance and the limits of available evidence. Formal animation-disabled/grayscale and majority-of-testers validation remains a later playtest concern, not an outstanding blocker for this accepted milestone.

**Scope:** Documentation-only closeout of the manual gate by owner approval. Preserve previous mechanical results and qualitative feedback; distinguish acceptance from unsupplied formal measurements. The originally planned full production smoke, grayscale/animation-disabled captures, and pre-outcome prediction sheet are waived as current blockers. Later prediction checks still cover conditional entry, different-cell entry, fixed-cell miss, adjacent rest, and shared targets. `Investigate` remains presentation-only until Listener exists.

**Non-goals:** No code/art repair during the gate, invented tester feedback, statistical market claims, new product rules, broad playtest program, or external transmission of project/tester data.

**Dependencies:** `M3.9.13`.

**Allowed file area:** Existing Lead-owned `Docs/Validation/M3.9IntentReadability.md` and status/dependency corrections in this roadmap only. Future screenshots/test captures stay in an explicit local directory outside the Unity project; no project asset or production change is part of this closeout.

**Acceptance criteria:** The owner explicitly approves the current PoC presentation; the Lead records the approval/date and previously accepted implementation evidence. Missing formal smoke/capture/prediction measurements are waived for this milestone only. Keep actual participant/response counts at zero and percentages not evaluable; do not claim that the contract's majority-of-testers criterion was measured or passed. Later M4.9/M8.8 playtest gates retain their requirements.

**Test plan:** Cross-check owner approval, card/umbrella/queue status, and the existing report's evidence limits. No Unity tests are rerun for documentation-only acceptance; automated results retain their original dates. No test filter is treated as human prediction evidence.

**Save and compatibility impact:** None; smoke uses an isolated test profile and does not write to the player's real profile directory.

**Completion:** Owner acceptance recorded on 2026-10-13; `M3.9.14` and the `M3.9` umbrella are closed. The existing report preserves observed feedback, repair evidence, and missing formal measurements. Any later code/art repair remains a separately scoped task.

---

## `M3.10` - Explicit turn-scenario regression

**Status:** `Done` - accepted 2026-10-13 under the owner-approved reduced scope. New sequence 2/2, combined controller/batch EditMode 83/83, and focused presentation PlayMode 3/3 passed; failed/skipped/inconclusive 0. Implementation and acceptance checks were performed directly by the Lead; the owner waived Developer and Reviewer delegation for this task. This test evidence is separate from M3.6.3's owner-confirmed smoke acceptance on 2026-10-08 and M3.9.14's owner-approved PoC closeout on 2026-10-13.
**Priority:** P0 test gate
**Related contract:** sections 11, 16, 21.2, 22, and 27.9.

**Rationale:** Before adding more mechanics, preserve concrete examples of correct turns: where actors end up, which announced attack hits or misses, what an action costs, and when the board stops accepting commands. Existing domain APIs can execute these examples without a scene. A portable recording framework is not needed to verify those rules and would add a second state description to maintain before anyone needs exported bug recordings.

**Current behavior:** One synchronous `TurnController` already composes the accepted player resolver and `EnemyBatchTurnPhases`. Existing tests cover individual phases and multi-enemy conflicts. Presentation consumes completed results rather than deciding gameplay.

**Expected outcome:** Short, authored command sequences run through the real controller on fresh independent boards. Tests assert explicit expected state and typed events after each attempt, including rejected and terminal attempts. Existing presentation scenarios verify the same accepted rules with animations enabled and disabled.

**Scope:** Add the sequence in M3.10.1 and run the bounded domain/presentation gate in M3.10.2. Reuse existing fixtures and helpers; no new runtime service, assembly, package, or general-purpose replay fixture.

**Extension rule:** Each new mechanic adds or updates focused scenarios in its owning test fixture with explicit initial input, ordered commands, expected intermediate results, and free-rejection/terminal assertions where relevant. Do not introduce diagnostic snapshots, command-format versions, or canonical state hashes solely to satisfy this gate. Full portable replay and its eventual coverage/version contract belong to deferred `M9.7`.

**Non-goals:** No recorder, JSON command format, canonical state-hash framework, second AI/resolver, concurrency audit, automatic gameplay capture, generator, player-save change, mid-board resume, or production integration.

**Dependencies:** Accepted M3.5, M3.7/M3.8 domain behavior and M3.9.11/M3.9.13 automated presentation behavior. Manual acceptance remains separate evidence: M3.6.3 smoke and M3.9.14 PoC readability are already closed by their recorded owner approvals.

**Allowed file area:** `Assets/Tests/EditMode/TurnControllerTests.cs`, `Docs/TechnicalRoadmap.md`, and the related implementation-timing clarification in `Docs/GameDesignContract.md`. Other existing test files are executed unchanged; no manual project-settings edit is part of this task.

**Acceptance criteria:** Fresh runs and both enemy input orders match explicit movement/rest/attack/resource/event expectations. A rejected command neither consumes resources nor replaces locked plans; starvation stops enemy phases, and commands after termination have no effects. Existing multi-enemy permutations and animation-on/off scenarios pass with nonzero counts. No diagnostic work is added to normal gameplay.

**Test plan:** EditMode `HallowBlaze.Tests.EditMode.TurnControllerTests` and `HallowBlaze.Tests.EditMode.EnemyBatchTests`; PlayMode `HallowBlaze.Tests.PlayMode.EnemyIntentPresentationTests.AnnouncedConditionalOutcomes_HaveAnimationParity` and `HallowBlaze.Tests.PlayMode.EnemyIntentPresentationTests.ReplayBoundary_PreservesLockedDisplayUntilNextPublication`. Fresh Unity XML/logs stay outside the project.

**Save and compatibility impact:** None. Tests use synthetic state and existing isolated presentation fixtures; no profile/player data is exported. Deferred replay is not a prerequisite for save migration or generation.

**Completion:** Both children below are accepted. The previous fifteen replay implementation children are superseded by this reduced scope, not outstanding M3 work; future capability planning is consolidated in M9.7.

---

## `M3.10.1` - Assert a complete multi-turn command sequence

**Status:** `Done` - accepted 2026-10-13; focused EditMode 2/2 passed, each input-order case executes two fresh sequences.
**Priority:** P0
**Related contract:** sections 10.2, 11.1, 11.3.1, and 16.

**Rationale:** A phase can pass in isolation while its retained state is wrong on the next turn. A short sequence makes those boundaries observable without recording or reconstructing arbitrary player sessions.

**Scope:** In the existing controller fixture, compose the real batch adapter and resolver. Assert initial plans, two enemy moves, free rejection during rest, one rest turn, a fixed-cell miss and conditional hit after player escape, starvation, and rejection after termination. Repeat with normal/reversed enemy input and fresh owners. Check ordered typed event payloads, positions, resources, cadence, retained plans, and one action cost per accepted turn.

**Non-goals:** No production source edit, duplicate rules, new fixture, serializer, hashing, or generated board.

**Allowed file area:** `Assets/Tests/EditMode/TurnControllerTests.cs` only.

**Acceptance criteria:** Every attempt has a concrete expected result; repeated equal failures are not accepted as proof of correctness. Rejection preserves the exact retained plan references. The terminal latch prevents later effects and leaves unexecuted enemy plans unchanged.

**Test plan:** EditMode `HallowBlaze.Tests.EditMode.TurnControllerTests.ScenarioSequence_PreservesExplicitOutcomesAcrossFreshRuns`.

**Save and compatibility impact:** None; synthetic state only.

---

## `M3.10.2` - Reuse multi-enemy and presentation scenario gates

**Status:** `Done` - accepted 2026-10-13; combined EditMode 83/83 and focused PlayMode 3/3 passed with no failures, skips, or inconclusive cases.
**Priority:** P0
**Related contract:** sections 11, 18, 21.2, and 22.

**Rationale:** Existing fixtures already describe correct contested moves, swaps, live occupancy, removed actors, announced attacks, and presentation timing. Re-running them is useful regression evidence; copying them into a new diagnostics framework would not add rule coverage.

**Scope:** Execute the two domain fixtures and two presentation methods listed by the umbrella. Inspect fresh reports for expected identities and nonzero counts. Reuse explicit state/view/HUD/intent assertions in both animation modes and the held-presentation input gate. No new headless-replay comparison is claimed.

**Non-goals:** No source repair inside this test gate, manual readability acceptance, new snapshots/hash, performance benchmark, or runtime recorder.

**Dependencies:** `M3.10.1`, accepted M3.8/M3.9 automated fixtures.

**Allowed file area:** Roadmap status only; existing tests run unchanged.

**Acceptance criteria:** Both domain fixtures and all three filtered PlayMode cases pass. Animation timing cannot cause a second resolution, move a locked target, or change final authoritative resources. Manual M3 gates retain their own status.

**Test plan:** The umbrella's exact EditMode/PlayMode filters, using Unity CLI batchmode when the live Pipeline is unreachable.

**Save and compatibility impact:** None; existing isolated fixtures remain unchanged.

---

## `M3.11` - Route-leg state and stable board address (tracking umbrella)

**Status:** `Done`
**Priority:** P0 architecture gate
**Related contract:** sections 4-8, 16, 21, and [accepted route-leg contract](GameDesignContract.md#272-route-legs-local-boards-and-days).

**Completion (2026-10-14):** M3.11.1-M3.11.32 are accepted with full EditMode `635/635` and production-focused PlayMode `39/39`, zero failures/skips. The owner explicitly assigned Lead, Developer, and Reviewer to the same assistant for this task: final review is self-review, not independent review. [Acceptance and all child evidence](Validation/M3.11RouteAddress.md). Child starting-state descriptions and staged-cutover requirements below record the implementation sequence, not the final default schema.

**Rationale:** Segment authoring, travel-state transitions, identity/seed derivation, stale-outcome guards, save migration, and scenario regression are separate acceptance surfaces. A single domain model assignment must not also change scenes, rewrite persistence, and convert route selection.

**Current behavior:** World edges expose authored stable segments; `RunState` owns checkpoint/day/history and optional immutable active-leg state. Session derives full segment addresses and validates runtime/outcome identity before effects. Normal run saves write v2 and read supported v1/v2; profile schema is unchanged. Production `WorldMapService.ChooseRoute()` deliberately retains the legacy checkpoint flow until M3.12. Multi-board orchestration and pre-render intro checkpointing are not active. Portable replay remains deferred to M9.7.

**Expected outcome:** Edges expose ordered non-empty stable segment definitions. The run owns a reached checkpoint, completed-day count, structured history, and an optional persisted active leg with a unique run-local traversal ID. The leg has one 1-based displayed day, stable segment cursor/progress, and `Pending`/`Consumed` intro state. A `BoardAddress` identifies run, traversal, edge, segment, day, generation version/configuration, and deterministic seed. Separate child acceptance precedes production travel flow in M3.12.

**Source-of-truth correction:** Section 27.2 already accepts `Pending`/`Consumed`, with `Consumed` durably checkpointed before rendering for at-most-once intro semantics. `Presented` and checkpoint-after-render wording in older planning text is not the governing rule. This umbrella implements only the state/serialization/identity foundation; before M3.12 becomes `Ready`, its own planning must be aligned with the accepted contract. No Day UI or crash checkpoint orchestration is implemented here.

**Delegation readiness:** Each child receives one effect, actual accepted neighboring APIs, one existing/shared test helper, exact input -> output examples, a closed 1-2 file scope, and one filter. The Lead supplies the stable segment registry, generation/configuration identifiers, explicit legacy compatibility table, new schema/version mapping, and fixed seed vectors before their owning children become `Ready`. Unresolved content/profile compatibility decisions are owner gates, not permission for a Developer to reset data. New/materially changed public APIs include accurate English XML contracts.

**Ownership and compilation boundary:** Keep World/State/Session/Persistence responsibilities and existing assembly references. State values accept validated stable IDs/value inputs, not `WorldDefinition`, Unity objects, or profile owners. Cross-owner coordination lives in Session. Introduce optional/new APIs before changing callers; keep legacy constructors/reader paths as explicit checkpoint-only adapters until their named cutover. Each child compiles with unchanged callers; no private-field reflection, mutable duplicate travel log, or arbitrary placeholder identity is allowed. A missing access/reference/fixture requires a separate bounded prerequisite.

**Compatibility boundary:** Existing production route selection remains checkpoint-based until M3.12 activates leg travel. Preserve it through an explicitly identified adapter; new active-leg APIs never pretend the destination has already been reached. New published world JSON names its segments explicitly; the temporary five-argument edge/old JSON adapter uses the Lead's frozen one-segment mapping, not list position or Unity identity. Ordered segment lists define travel order, but board identity/seed never uses an ordinal cursor as a substitute for stable segment ID. Existing profile/world binding must remain valid; do not silently bump world identity/version or reset a profile when adding metadata.

**Scope:** Execute segment/value/catalogue/authoring children, run checkpoint and one-transition-at-a-time children, address/seed/request/guard children, independent v2 DTO/mapping/migration/activation children, explicit travel/address/persistence scenarios, and the Lead-owned integration gate below. M3.11.27-31 are test-only checks, not prerequisites for diagnostic infrastructure.

**Non-goals:** No production `ChooseRoute` cutover, multi-board scene flow, intro rendering/checkpoint orchestration, discovery commits, resource observation values, tool-source availability, generator/RNG-stream rewrite, backpack/satiety, mid-board save, scene/prefab edits, package/settings/assembly changes, or unrelated documentation migration. The observation extension remains owned by the active leg; do not invent future data now.

**Dependencies:** Full acceptance of `M2.7` and `M3.10`, with accepted O-007/O-008/section 27.2 semantics. M3.12/M4 are consumers, never prerequisites of this umbrella.

**Allowed file area:** Only each child's exact source/test paths and the single Lead-owned validation report. No blanket permission to edit Core, world assets, or production callers. Unity-generated metadata is inspected, not invented; existing GUIDs are preserved.

**Execution order:** The owner authorized all children in one combined-role task with one writer. Implementation proceeded through focused validation slices, keeping v2 DTO/mapper/migration and explicit codec callable before the M3.11.25 default activation. The pre-activation integrated gate passed `41/41`; explicit scenario regression preceded final review and the fresh full integration gates. No subagents or separate independent reviewer were used.

**Acceptance criteria:** Published edges/segments are valid and globally unique; unchanged stable identity has stable addressing/seed independent of catalogue enumeration. Different supported segment/traversal contexts do not alias through node/day-only derivation; equality always compares full identity, not a 32-bit seed. Repeated edge traversal has a new persisted leg ID. Day 1 starts from zero completed days; intermediate segment advancement changes neither day nor checkpoint. Intro consumption is idempotent and persisted. Parallel edges remain distinct in structured history. Foreign run/leg/edge/segment/day/config outcomes are rejected before effects. Old v1 run migration yields a reached checkpoint without fabricated edges/legs, preserving resources/tools/profile. New run/address state round-trips and matches explicit expected travel/turn outcomes. All thirty-two children and the full EditMode gate are accepted; no portable replay/hash implementation is required.

**Test plan:** Completed named child checks reuse existing World/RunState/Persistence fixtures and one `RouteLegTests` fixture. The final full EditMode gate passed `635/635`; startup/lifecycle/infrastructure PlayMode passed `39/39`, including the production foreign-address guard. The report maps every child to executed tests and records the combined-role review limitation.

**Save and compatibility impact:** Explicit v1 -> v2 run migration; profile schema/data is unchanged. `completedDayCount = old currentDay`, last reached node is preserved, active leg is absent, and old route nodes become explicitly legacy checkpoint entries with no invented edge/traversal/day evidence. Unrecoverable run input fails with existing controlled recovery while profile remains usable. V2 stores traversal sequence/history and active segment/intro state at stable boundaries, not a mid-board snapshot.

**Required handoff:** Child evidence, state/ownership diagram, version/migration/compatibility table, authored segment registry, fixed seed vectors, stale-identity matrix, new JSON round-trips, explicit scenario outcomes, and concrete M3.12 readiness requirements. Never present the foundation as completed multi-board travel.

---

## `M3.11.1` - Define one stable route segment

**Status:** `Done`
**Priority:** P0
**Related contract:** section 27.2.

**Rationale:** A segment value must be accepted before edges or persistence depend on its identity.

**Current behavior:** World edges have no addressable segment type.

**Expected outcome:** One immutable segment has a stable ID and explicit generation/configuration identifiers needed by its future board address.

**Scope:** Add `RouteSegmentDefinition` with validated stable IDs and positive generation version, using the Lead's minimal field table. Keep generation configuration a stable identifier, not an implemented generator or asset reference.

**Non-goals:** No edge collection, world registry, segment length policy, template/generator, run state, or asset creation.

**Dependencies:** `M3.10`, `M2.7`.

**Allowed file area:** Proposed `Assets/Scripts/Core/World/RouteSegmentDefinition.cs`; existing `Assets/Tests/EditMode/WorldDefinitionTests.cs`.

**Acceptance criteria:** Valid values are immutable and preserve IDs exactly; null/blank/surrounding-whitespace IDs and invalid generation versions fail. Identity is not an index or display label.

**Test plan:** EditMode filter `HallowBlaze.Tests.EditMode.WorldDefinitionTests.RouteSegment_ValidatesStableGenerationIdentity`.

**Save and compatibility impact:** No default save/content path changes yet; published IDs become migration-sensitive once authored.

**Required handoff:** Field/validation table and actual future-consumer API.

---

## `M3.11.2` - Give an edge an ordered segment list

**Status:** `Done`
**Priority:** P0
**Related contract:** section 27.2.

**Rationale:** Route length must derive from one ordered list rather than a second mutable count.

**Current behavior:** Existing edge constructors describe endpoints/direction/clue only.

**Expected outcome:** An edge exposes a detached non-empty segment list and derived length while existing callers still compile.

**Scope:** Add the explicit segment-aware overload and validation to `WorldEdgeDefinition`. Preserve the old constructor through the Lead's documented frozen singleton mapping for legacy checkpoints; do not silently reorder segments. This adapter is transitional, not the published multi-board format.

**Non-goals:** No JSON, global duplicate detection, caller migration, production travel, or independently stored length.

**Dependencies:** `M3.11.1`.

**Allowed file area:** Existing `Assets/Scripts/Core/World/WorldEdgeDefinition.cs`; existing `Assets/Tests/EditMode/WorldDefinitionTests.cs`.

**Acceptance criteria:** Order/length are correct and source-list mutation cannot change an edge. Empty/null/duplicate segment input fails. Old callers retain endpoint behavior and the documented stable compatibility segment.

**Test plan:** EditMode filter `HallowBlaze.Tests.EditMode.WorldDefinitionTests.EdgeSegments_AreOrderedDetachedAndNonempty`.

**Save and compatibility impact:** Existing checkpoint behavior remains compatible; no fabricated active leg.

**Required handoff:** Constructor compatibility mapping, order/length evidence, and duplicate/null diagnostics.

---

## `M3.11.3` - Enforce published segment uniqueness

**Status:** `Done`
**Priority:** P0
**Related contract:** sections 21.3 and 27.2.

**Rationale:** Per-edge validation cannot detect the same stable segment ID reused on another road.

**Current behavior:** `WorldDefinition` validates node/edge identity, not global segment identity.

**Expected outcome:** A catalogue rejects duplicate segment IDs across its published edges and provides an unambiguous segment-to-edge lookup.

**Scope:** Extend only catalogue construction/read-only lookup using accepted edge lists and ordinal stable keys. Preserve semantic segment order within each edge and existing node/edge ordering/lookups. Reuse existing exception conventions rather than changing the graph diagnostic system.

**Non-goals:** No graph distance rules, authoring codec/data, route state, seed computation, or changes to graph validator contracts.

**Dependencies:** `M3.11.2`.

**Allowed file area:** Existing `Assets/Scripts/Core/World/WorldDefinition.cs`; existing `Assets/Tests/EditMode/WorldDefinitionTests.cs`.

**Acceptance criteria:** Duplicate IDs fail with deterministic segment/edge context. Valid lookup is independent of node/edge enumeration; segment order within its owning edge remains intact. Existing graph access is preserved.

**Test plan:** EditMode filter `HallowBlaze.Tests.EditMode.WorldDefinitionTests.Catalogue_RejectsGlobalSegmentAliases`.

**Save and compatibility impact:** Invalid published identity cannot become a save/address binding.

**Required handoff:** Duplicate/lookup examples and stable registry ordering.

---

## `M3.11.4` - Read explicit authored segments

**Status:** `Done`
**Priority:** P0
**Related contract:** sections 21.3 and 27.2.

**Rationale:** Authoring JSON must carry the approved stable identities rather than recreate them from array positions.

**Current behavior:** `WorldDefinitionJson` materializes only legacy edge fields.

**Expected outcome:** Structured JSON segment rows build the accepted definitions in declared order.

**Scope:** Extend the existing edge DTO/parser for explicit segment fields, reusing strict Newtonsoft parsing. Temporarily support absent legacy segment fields through the same documented singleton mapping as M3.11.2; explicit null/empty/malformed lists are errors, not fallback. Preserve unknown/duplicate-property rejection.

**Non-goals:** No world asset edit, new parser/package, profile-version reset, generator, or constructor redesign.

**Dependencies:** `M3.11.3`.

**Allowed file area:** Existing `Assets/Scripts/Core/World/WorldDefinitionJson.cs`; existing `Assets/Tests/EditMode/WorldDefinitionTests.cs`.

**Acceptance criteria:** Explicit rows preserve IDs/order/configuration; malformed/duplicate IDs fail without a partial catalogue. Legacy JSON uses only the named compatibility path; explicit bad input cannot be mistaken for legacy absence.

**Test plan:** EditMode filter `HallowBlaze.Tests.EditMode.WorldDefinitionTests.WorldJson_ReadsExplicitSegmentsAndRejectsMalformedRows`.

**Save and compatibility impact:** Existing authoring still loads during the staged conversion; profile schema remains unchanged.

**Required handoff:** New JSON row example and explicit legacy-versus-invalid parsing cases.

---

## `M3.11.5` - Author the prototype segment registry

**Status:** `Done`
**Priority:** P0
**Related contract:** section 27.2.

**Rationale:** Published content needs stable authored identities before an address is persisted.

**Current behavior:** The prototype world omits segment metadata and uses the transitional adapter.

**Expected outcome:** Every prototype edge has the Lead-approved non-empty explicit segment/configuration list.

**Scope:** Update only prototype JSON and its focused catalogue test with the frozen registry supplied before delegation. Preserve nodes/topology/endpoints/clues and the accepted profile/world binding. Segment counts are authored input; neither one nor five is a universal invariant. If adding metadata requires a world-version compatibility decision, resolve it before this child becomes `Ready`.

**Non-goals:** No authoring new roads/biomes, parser changes, generator behavior, profile reset/migration, or scene assets.

**Dependencies:** `M3.11.4`.

**Allowed file area:** Existing `Assets/GameData/World/prototype-world.json`; existing `Assets/Tests/EditMode/WorldDefinitionTests.cs`.

**Acceptance criteria:** Real authored data loads with non-empty globally unique segments and matches the supplied registry exactly. Existing graph/route choices and profile/world identity remain valid; no node/edge discovery ID changes.

**Test plan:** EditMode filter `HallowBlaze.Tests.EditMode.WorldDefinitionTests.PrototypeWorld_HasFrozenExplicitSegmentRegistry`.

**Save and compatibility impact:** Stable segment IDs/configurations become compatibility-sensitive; no unapproved world/profile version change.

**Required handoff:** Exact registry and proof that existing profile binding/topology was preserved.

---

## `M3.11.6` - Represent structured travel and legacy checkpoints

**Status:** `Done`
**Priority:** P0
**Related contract:** sections 27.1 and 27.2.

**Rationale:** A destination node alone cannot distinguish parallel edges; old saves cannot truthfully reconstruct an edge.

**Current behavior:** Run history is a sequence of node IDs.

**Expected outcome:** One immutable travel entry distinguishes a completed addressed traversal from an explicitly legacy reached-node checkpoint.

**Scope:** Add a tagged value with validated run-local leg ID, edge/from/to/day/progress fields for completed travel and a separate legacy checkpoint form with only evidence actually present in v1. Keep unknown legacy edge/day/traversal information absent, not guessed. Include explicit factories and equality appropriate to ordered history.

**Non-goals:** No migration JSON, profile summary rewrite, active progress owner, atlas observations, or inferred parallel-edge selection.

**Dependencies:** `M3.11.5`.

**Allowed file area:** Proposed `Assets/Scripts/Core/State/TravelHistoryEntry.cs`; proposed `Assets/Tests/EditMode/RouteLegTests.cs`.

**Acceptance criteria:** Parallel-edge completed entries differ even with the same destination. Legacy entries cannot claim fabricated edge/leg/day evidence. Invalid mixed tags/fields and contradictory completed progress fail.

**Test plan:** EditMode filter `HallowBlaze.Tests.EditMode.RouteLegTests.TravelEntry_DistinguishesParallelEdgesAndLegacyEvidence`.

**Save and compatibility impact:** Defines the explicit safe v1 history representation for the later v2 mapper.

**Required handoff:** Entry field/tag/invariant table and old node -> legacy entry examples.

---

## `M3.11.7` - Define one validated active leg

**Status:** `Done`
**Priority:** P0
**Related contract:** section 27.2.

**Rationale:** The active leg's cursor, completed segments, displayed day, and intro state must agree before RunState can own it.

**Current behavior:** No pure active-leg value exists.

**Expected outcome:** An immutable leg snapshot records traversal/edge/endpoints, ordered stable segment/configuration values, current cursor, completed count, day, and `Pending`/`Consumed`.

**Scope:** Add the value and intro-state enum in one source. Accept stable value inputs rather than a World/Unity dependency; validate non-empty detached ordered segments, cursor/count consistency, positive day, and legal intro states. Keep source/checkpoint identity separate from destination. Document the observation-owner extension without implementing an accumulator.

**Non-goals:** No run mutation, leg-ID allocator, progress service, rendering/checkpoint I/O, observations, or world catalogue edits.

**Dependencies:** `M3.11.6`.

**Allowed file area:** Proposed `Assets/Scripts/Core/State/ActiveRouteLegState.cs`; existing `Assets/Tests/EditMode/RouteLegTests.cs`.

**Acceptance criteria:** Valid initial/intermediate/consumed snapshots are immutable and internally consistent. Invalid index/count/day/IDs/config/state fail. `Presented` is not a supported persisted state; no value stores GameObjects or duplicate board position state.

**Test plan:** EditMode filter `HallowBlaze.Tests.EditMode.RouteLegTests.ActiveLeg_ValidatesDetachedProgressAndIntroState`.

**Save and compatibility impact:** Durable intro state follows accepted pre-render `Consumed` semantics; persistence is a later child.

**Required handoff:** Cursor/count/day/intro invariant matrix and State-only dependencies.

---

## `M3.11.8` - Add checkpoint and history ownership to the run

**Status:** `Done`
**Priority:** P0
**Related contract:** sections 27.1 and 27.2.

**Rationale:** Structured history must have one owner before leg transitions are added.

**Current behavior:** `RunState` stores legacy day/node and a mutable internal node-route list.

**Expected outcome:** The run exposes completed-day count, reached checkpoint, ordered structured history, and an optional leg slot while existing checkpoint callers still compile.

**Scope:** Add the ownership/read/import/reset boundary to `RunState`. Use structured history as the sole travel-history authority; derive any temporary node-route compatibility view rather than maintaining a second mutable log. Existing checkpoint APIs/imports create explicit legacy checkpoint entries. Provide validated stable-boundary restore for the later mapper; no active-leg starts/progress yet. Preserve the existing constructor/configuration adapter.

**Non-goals:** No service/caller rewrite, leg activation, schema, profile reset, duplicate travel ledger, or new UI day rendering.

**Dependencies:** `M3.11.7`.

**Allowed file area:** Existing `Assets/Scripts/Core/State/RunState.cs`; existing `Assets/Tests/EditMode/RunStateTests.cs`.

**Acceptance criteria:** Fresh checkpoint has zero completed days and no active leg; legacy initial day maps to completed days. Reset clears only run-owned travel data, not profile knowledge. History/view imports are detached and ordered; invalid restore leaves the run unchanged. Existing resource/tool/checkpoint contracts remain usable.

**Test plan:** EditMode filter `HallowBlaze.Tests.EditMode.RunStateTests.CheckpointTravelState_HasOneHistoryOwnerAndSafeReset`.

**Save and compatibility impact:** Runtime foundation only; default serializer remains v1 until the explicit cutover.

**Required handoff:** Field owners, compatibility projection, validated restore operation, and reset evidence.

---

## `M3.11.9` - Start one leg without arriving at its destination

**Status:** `Done`
**Priority:** P0
**Related contract:** section 27.2.

**Rationale:** Choosing an edge needs a pure run operation before orchestration can safely start travel.

**Current behavior:** M3.11.8 provides ownership but no addressed leg start.

**Expected outcome:** One validated start creates a unique run-local leg ID, first segment, next displayed day, and `Pending`, leaving the reached checkpoint/completed days unchanged.

**Scope:** Add the single start transition to `RunState`, taking validated stable route values from Session callers. Persist a monotonic/deterministic traversal sequence so repeating an edge after a later completion gets a distinct ID; no clock/GUID/cosmetic RNG. Validate source checkpoint, active status, no existing leg, and overflow before mutation. Do not call this operation from production route selection yet.

**Non-goals:** No intermediate/final transition, discovery/save, WorldMapService cutover, profile knowledge, or generated scenes.

**Dependencies:** `M3.11.8`.

**Allowed file area:** Existing `Assets/Scripts/Core/State/RunState.cs`; existing `Assets/Tests/EditMode/RouteLegTests.cs`.

**Acceptance criteria:** Zero completed days yields Day 1; start does not append completed traversal, move checkpoint, or mark discovery. Bad/repeated/concurrent-context/overflow starts leave all fields unchanged. Sequence restores safely without ID reuse.

**Test plan:** EditMode filter `HallowBlaze.Tests.EditMode.RouteLegTests.StartLeg_CreatesPendingIdentityWithoutArrival`.

**Save and compatibility impact:** Sequence/leg fields must later be stored in v2 and covered by explicit scenarios; diagnostic hash coverage is deferred to M9.7. No default file writes here.

**Required handoff:** Start transition before/after fields, deterministic ID examples, and rejected/overflow cases.

---

## `M3.11.10` - Consume the intro idempotently in run state

**Status:** `Done`
**Priority:** P0
**Related contract:** section 27.2.

**Rationale:** At-most-once rendering requires one explicit state transition, not a volatile view flag.

**Current behavior:** New legs are Pending; no operation marks the intro consumed.

**Expected outcome:** The matching active leg transitions Pending -> Consumed once, with repeated consumption returning no change.

**Scope:** Add the intro-state transition only, guarded by active traversal identity. Preserve cursor/day/history/resources. Document that the future service must durably save this state before rendering; this pure API alone is not persistence or a successful intro display.

**Non-goals:** No UI, save-store call, phase advancement, intro replay/retry policy, or mark-after-render state.

**Dependencies:** `M3.11.9`.

**Allowed file area:** Existing `Assets/Scripts/Core/State/RunState.cs`; existing `Assets/Tests/EditMode/RouteLegTests.cs`.

**Acceptance criteria:** First valid consumption changes only intro state; repeated matching call is idempotent. Wrong/no/terminal leg cannot consume another traversal. Rejected calls do not advance anything.

**Test plan:** EditMode filter `HallowBlaze.Tests.EditMode.RouteLegTests.IntroConsumption_IsIdentityGuardedAndIdempotent`.

**Save and compatibility impact:** Defines the state later round-tripped in v2; M3.12 owns durable-before-render ordering.

**Required handoff:** Pending/Consumed transition trace and the explicit durability obligation left for M3.12.

---

## `M3.11.11` - Advance one intermediate segment

**Status:** `Done`
**Priority:** P0
**Related contract:** section 27.2.

**Rationale:** Progress within a leg must not masquerade as another day or arrival.

**Current behavior:** The active leg can start/consume intro but cannot advance its cursor.

**Expected outcome:** A matching current-segment completion advances cursor/completed segment count exactly once and changes no day/checkpoint/history.

**Scope:** Add the intermediate transition to `RunState`, requiring expected leg ID and stable current segment ID. Only a consumed, active non-final segment advances; an old repeated segment cannot advance the new cursor. Validate before replacement of the immutable leg snapshot.

**Non-goals:** No final arrival, profile/discovery mutation, save/checkpoint service, scene load, atlas, or new Day intro.

**Dependencies:** `M3.11.10`.

**Allowed file area:** Existing `Assets/Scripts/Core/State/RunState.cs`; existing `Assets/Tests/EditMode/RouteLegTests.cs`.

**Acceptance criteria:** Two- and five-segment fixtures advance in declared order with one displayed day. Duplicate/stale/final/pending-intro/terminal input is rejected without progress/resource changes. Destination remains unreached and structured completed history unchanged.

**Test plan:** EditMode filter `HallowBlaze.Tests.EditMode.RouteLegTests.IntermediateSegment_AdvancesOnceWithoutDayOrArrival`.

**Save and compatibility impact:** Stable progress is later serializable; no boundary file writes in this child.

**Required handoff:** Segment-ID/index/count traces and duplicate/stale rejection behavior.

---

## `M3.11.12` - Complete the leg in run state once

**Status:** `Done`
**Priority:** P0
**Related contract:** section 27.2.

**Rationale:** Only final completion can change the reached checkpoint and append addressed travel history.

**Current behavior:** Intermediate progress is accepted; final run-state arrival is absent.

**Expected outcome:** A matching consumed final segment atomically reaches the destination, advances completed-day count once, appends one structured entry, and clears the active leg.

**Scope:** Add only final completion to `RunState`, reusing the accepted entry/leg APIs and traversal sequence. Validate final cursor/identity/status before mutation. Test repeated edge traversals through the already accepted start operation and distinguish their leg IDs. Keep profile discovery/observation/save orchestration for M3.12/M8.

**Non-goals:** No WorldMapService flow, profile edge/node discovery, sample aggregation, save I/O, terminal/death policy change, or UI.

**Dependencies:** `M3.11.11`.

**Allowed file area:** Existing `Assets/Scripts/Core/State/RunState.cs`; existing `Assets/Tests/EditMode/RouteLegTests.cs`.

**Acceptance criteria:** Valid final completion changes the intended run fields once; duplicate/non-final/foreign identities leave them unchanged. Parallel edges produce distinct entries. Reusing an edge on a later legal traversal generates a new ID and does not overwrite history; one leg counts as one completed day.

**Test plan:** EditMode filter `HallowBlaze.Tests.EditMode.RouteLegTests.FinalSegment_CommitsOneStructuredArrival`.

**Save and compatibility impact:** Stable completed checkpoint/history become v2 data; no profile changes here.

**Required handoff:** Final transition field table, parallel/repeated-edge examples, and operations deliberately left to M3.12.

---

## `M3.11.13` - Define complete board-address equality

**Status:** `Done`
**Priority:** P0
**Related contract:** sections 7, 16, and 27.2.

**Rationale:** Equality must distinguish repeated traversal and generation context even when node/day/seed happen to match.

**Current behavior:** Board requests use node-based identity.

**Expected outcome:** One immutable address validates and compares run ID, leg ID, edge ID, segment ID, displayed day, generation version/configuration ID, and board seed.

**Scope:** Add the State-owned value, ordinal equality, deterministic diagnostic representation, and ordinary dictionary hash support. Validate fields and distinguish structural equality from the diagnostic canonical replay hash. Do not use destination node, cursor ordinal, Transform, or only seed as identity.

**Non-goals:** No derivation, run mutation, request/caller migration, JSON DTO, or collision-free 32-bit-seed claim.

**Dependencies:** `M3.11.12`.

**Allowed file area:** Proposed `Assets/Scripts/Core/State/BoardAddress.cs`; existing `Assets/Tests/EditMode/RouteLegTests.cs`.

**Acceptance criteria:** Equal values compare equally; changing each identity field makes them unequal, including equal-seed cases. Day starts at 1; invalid identifiers/versions fail. Diagnostic output contains reproducible identity but no private player data.

**Test plan:** EditMode filter `HallowBlaze.Tests.EditMode.RouteLegTests.BoardAddress_UsesEveryStableIdentityField`.

**Save and compatibility impact:** Address fields are versioned in later DTO steps; portable replay integration is deferred to M9.7. No default persistence yet.

**Required handoff:** Identity/equality matrix and complete field table for persistence and future M9.7 diagnostic encoding.

---

## `M3.11.14` - Derive a stable segment address and seed

**Status:** `Done`
**Priority:** P0
**Related contract:** sections 16 and 27.2.

**Rationale:** Two segments must not share a board stream merely because their run/node/day context matches.

**Current behavior:** `RunState.GetBoardSeed()` hashes node/day; active leg/configuration values now exist independently.

**Expected outcome:** A pure Session factory produces the current leg's address and deterministic seed using an explicit versioned stable identity preimage.

**Scope:** Add address/seed derivation using the Lead's frozen encoding/domain/version vectors and accepted State values. Include root seed and run/leg/edge/stable segment/day/generation configuration; exclude catalogue enumeration and cursor ordinal. Reuse length-framed deterministic hashing conventions without introducing gameplay RNG streams. Validate world/segment/configuration associations before returning an address.

**Non-goals:** No generator/global RNG, request wiring, save, State-to-World dependency, profile, or changing production checkpoint seed before its adapter is ready.

**Dependencies:** `M3.11.13`, `M3.11.3`.

**Allowed file area:** Proposed `Assets/Scripts/Core/Session/BoardAddressFactory.cs`; existing `Assets/Tests/EditMode/RouteLegTests.cs`.

**Acceptance criteria:** Fixed vectors repeat exactly and distinguish the supplied two-segment/repeated-traversal/configuration cases. Reordering catalogue/segment definitions cannot change the seed of unchanged stable address inputs. No universal collision-free promise is made for finite int seeds; full address remains the identity authority.

**Test plan:** EditMode filter `HallowBlaze.Tests.EditMode.RouteLegTests.BoardSeed_HasStableSegmentIdentityVectors`.

**Save and compatibility impact:** Algorithm/generation version is explicit; no unversioned substitution of old node-based seed input.

**Required handoff:** Exact preimage/algorithm/version and observed vectors; no ordinal aliasing or cosmetic RNG input.

---

## `M3.11.15` - Carry addresses through request and outcome contracts

**Status:** `Done`
**Priority:** P0
**Related contract:** sections 7 and 27.2.

**Rationale:** A correct address is useless if results discard it and compare only node/day.

**Current behavior:** `BoardFlowContracts` stores the original node-based request in every outcome.

**Expected outcome:** Addressed requests/outcomes retain the exact full address and compare it without legacy fallback.

**Scope:** Add the segment-aware request creation/constructor path and address exposure in the same existing contract source; outcomes retain their original request/address. `CreateFromRun` uses the accepted factory when a leg exists; preserve explicit checkpoint-only old construction for unchanged callers. Addressed-versus-legacy requests never compare equal; context/destination metadata is not identity. Document inherited fields as compatibility metadata where appropriate.

**Non-goals:** No scene/travel flow, call-site mass migration, new terminal events, generator, or domain seed implementation in the contract.

**Dependencies:** `M3.11.14`.

**Allowed file area:** Existing `Assets/Scripts/Core/Session/BoardFlowContracts.cs`; existing `Assets/Tests/EditMode/RouteLegTests.cs`.

**Acceptance criteria:** Each outcome preserves request/address identity; foreign run/leg/edge/segment/day/configuration/seed compares false. No-address input cannot bypass an addressed guard, even with matching node/day/seed. Existing checkpoint callers compile and retain their explicitly legacy equality.

**Test plan:** EditMode filter `HallowBlaze.Tests.EditMode.RouteLegTests.BoardRequestAndOutcome_PreserveFullAddressIdentity`.

**Save and compatibility impact:** Requests/outcomes remain transient; run DTO is separate.

**Required handoff:** Constructor/factory/equality compatibility table and full foreign-field matrix.

---

## `M3.11.16` - Reject foreign addressed outcomes before effects

**Status:** `Done`
**Priority:** P0
**Related contract:** sections 7, 21.2, and 27.2.

**Rationale:** Current request equality must also agree with the active run/leg, not just another supplied request.

**Current behavior:** Request equality exists without a reusable current-state outcome guard.

**Expected outcome:** A pure guard validates the outcome against the expected active request and current run/leg address without mutation.

**Scope:** Add one Session guard using accepted full-address equality/factory and current run identity/status. Preserve an explicit no-leg checkpoint compatibility path; reject mixed addressed/legacy modes and stale traversal/segment/generation context. Return stable diagnostics including address context rather than only node/day. Do not apply arrival/death/progress or storage effects here.

**Non-goals:** No lifecycle flow, profile/discovery, duplicate exit advancement logic, scene loading, or guessed address from seed.

**Dependencies:** `M3.11.15`.

**Allowed file area:** Proposed `Assets/Scripts/Core/Session/BoardOutcomeIdentityGuard.cs`; existing `Assets/Tests/EditMode/RouteLegTests.cs`.

**Acceptance criteria:** Matching addressed input validates; each foreign field or stale current cursor/traversal is rejected with zero run/profile/save effects. Identical node/day/seed cannot rescue the wrong leg/segment. Checkpoint compatibility never accepts an addressed outcome.

**Test plan:** EditMode filter `HallowBlaze.Tests.EditMode.RouteLegTests.OutcomeGuard_RejectsForeignAddressBeforeMutation`.

**Save and compatibility impact:** No writes; stale input cannot reach a save operation.

**Required handoff:** Guard result/diagnostic matrix and the exact active-state inputs consumed.

---

## `M3.11.17` - Validate addressed runtime composition

**Status:** `Done`
**Priority:** P0
**Related contract:** sections 7, 21.1, and 27.2.

**Rationale:** The legacy runtime composer must not validate a segment request against the old node-derived seed.

**Current behavior:** `LegacyBoardRuntimeComposer.ValidateIdentity` calls the old node/day seed and node matching.

**Expected outcome:** Runtime composition validates addressed input using the accepted full identity path while retaining unchanged checkpoint composition.

**Scope:** Replace only the composer's identity validation branch with accepted factory/guard operations. Keep descriptor validation, terrain/index construction, deterministic entity IDs, and view registry unchanged. An addressed request uses current leg/configuration identity and contextual metadata; a checkpoint-only request uses the documented legacy adapter. No production leg is started here.

**Non-goals:** No board generator, enemy migration, view layout, runtime ownership redesign, travel scene flow, or weaker validation.

**Dependencies:** `M3.11.16`.

**Allowed file area:** Existing `Assets/Scripts/Presentation/Runtime/LegacyBoardRuntimeComposer.cs`; existing `Assets/Tests/EditMode/BoardRuntimeCompositionTests.cs`.

**Acceptance criteria:** A supplied valid addressed fixture composes; foreign segment/leg/configuration and mixed mode fail before runtime publication. Existing checkpoint fixtures still compose. Invalid composition does not mutate the run or publish partial registry/state.

**Test plan:** EditMode filter `HallowBlaze.Tests.EditMode.BoardRuntimeCompositionTests.AddressedComposition_RejectsStaleIdentityWithoutPartialRuntime`.

**Save and compatibility impact:** None; runtime remains reconstructed/transient.

**Required handoff:** Addressed/legacy validation trace and preserved descriptor/registry behavior.

---

## `M3.11.18` - Wire the guarded production outcome boundary

**Status:** `Done`
**Priority:** P0
**Related contract:** sections 7, 21.5, and 27.2.

**Rationale:** A pure guard needs a single production entry point before lifecycle effects.

**Current behavior:** `GameManager` checks active request and run/node/day fields at outcome admission.

**Expected outcome:** Production outcome admission uses the accepted full-address guard before resource/lifecycle/save/scene effects.

**Scope:** Replace only duplicated identity validation in the current `GameManager` outcome boundary. Reuse accepted request/runtime composition and existing one-outcome/one-coordinator ownership; use isolated startup fixture helpers. Preserve production checkpoint behavior. Test foreign addressed admission without activating multi-board route choice or changing matched-outcome travel semantics, which belong to M3.12.

**Non-goals:** No route selection cutover, segment advance orchestration, discovery timing, new outcomes/controller, Day UI, scene/prefab edit, or persistence migration.

**Dependencies:** `M3.11.17`.

**Allowed file area:** Existing `Assets/Scripts/GameManager.cs`; existing `Assets/Tests/PlayMode/BoardRuntimeStartupTests.cs`.

**Acceptance criteria:** Foreign run/leg/segment/configuration calls reach no lifecycle/save/scene sink; duplicate/stale callbacks retain existing guard behavior. Legacy checkpoint positive flow is unchanged. Addressed tests use the accepted runtime/guard seam, never a second resolver or private controller replacement.

**Test plan:** PlayMode filter `HallowBlaze.Tests.PlayMode.BoardRuntimeStartupTests.ForeignBoardAddress_CannotReachProductionOutcomeEffects`.

**Save and compatibility impact:** No format changes; tests isolate all storage from player data.

**Required handoff:** Guard-before-effects trace, sink/resolution counts, and explicit matched active-leg flow still deferred to M3.12.

---

## `M3.11.19` - Define the independent v2 run document

**Status:** `Done`
**Priority:** P0
**Related contract:** sections 21.4, 27.1, and 27.2.

**Rationale:** DTO shape and version validation must be accepted before replacing the default save path.

**Current behavior:** `RunStateDto` is v1; no durable leg/progress/intro/traversal-history data exists.

**Expected outcome:** A separate explicit v2 DTO family names all run-owned travel data and preserves resources/tools/status.

**Scope:** Add `RunStateV2Dto` and its small nested travel/segment DTOs in one source, following existing opt-in JSON conventions. Include completed-day count, reached checkpoint, traversal sequence, tagged ordered history, optional active leg with Pending/Consumed and its ordered segment/configuration cursor values. Store reproducible address inputs without creating a separately mutable competing address cache. Leave the old DTO/default version untouched.

**Non-goals:** No mapper, migration/default serializer activation, profile DTO, storage path, resource observations, or mid-board state.

**Dependencies:** `M3.11.18`.

**Allowed file area:** Proposed `Assets/Scripts/Core/Persistence/Dto/RunStateV2Dto.cs`; existing `Assets/Tests/EditMode/PersistenceDtoTests.cs`.

**Acceptance criteria:** Opt-in field/tag names and version are explicit; required fields/nullability/intro IDs match accepted State contracts. V1 class/current behavior is unchanged; v2 cannot accidentally serialize as v1 or store Unity references.

**Test plan:** EditMode filter `HallowBlaze.Tests.EditMode.PersistenceDtoTests.RunV2Dto_HasExplicitTravelSchemaWithoutV1Cutover`.

**Save and compatibility impact:** Defines v2 only; no production write/read cutover yet.

**Required handoff:** V1/v2 field mapping and required/optional/tag table with State owners.

---

## `M3.11.20` - Map current travel state to v2 and back

**Status:** `Done`
**Priority:** P0
**Related contract:** sections 21.4 and 27.2.

**Rationale:** A mapper must round-trip the domain's stable boundary rather than patch private fields or invent progress.

**Current behavior:** V2 shape exists; `RunStateMapper` still serves v1 checkpoint serialization.

**Expected outcome:** A dedicated v2 mapper validates and reconstructs independent checkpoint/active/terminal run state using accepted public restore operations.

**Scope:** Add one mapper for the new DTO family; reuse existing tool/resource/status validation patterns and M3.11.8's restore API. Validate leg/history/sequence/day/checkpoint/intro invariants before publishing a run. Recompute address from restored inputs using the accepted factory at Session-level tests, not by adding a State/World dependency to Persistence.

**Non-goals:** No v1 conversion, serializer default change, world discovery/profile, private setters/reflection, storage I/O, or DTO redesign.

**Dependencies:** `M3.11.19`, `M3.11.12`.

**Allowed file area:** Proposed `Assets/Scripts/Core/Persistence/Mapping/RunStateV2Mapper.cs`; existing `Assets/Tests/EditMode/PersistenceDtoTests.cs`.

**Acceptance criteria:** Checkpoint, Pending, Consumed, intermediate, and terminal fixtures preserve every field and independent collections. Invalid sequence/progress/day/tag combinations fail with controlled field context and no partial run. Next legal traversal after restore cannot reuse an existing ID.

**Test plan:** EditMode filter `HallowBlaze.Tests.EditMode.PersistenceDtoTests.RunV2Mapper_RoundTripsAllStableTravelBoundaries`.

**Save and compatibility impact:** V2 round-trip APIs exist independently; old production serializer still unchanged.

**Required handoff:** Field-by-field comparison, corruption diagnostics, and persisted address reconstruction evidence.

---

## `M3.11.21` - Migrate one validated v1 run to a checkpoint

**Status:** `Done`
**Priority:** P0
**Related contract:** section 27.1 and the explicit M3.11 migration contract.

**Rationale:** Old node history has no truthful traversal or segment evidence; migration must not fabricate it.

**Current behavior:** Valid v1 documents load through the existing mapper only.

**Expected outcome:** One pure migrator converts v1 into validated v2 checkpoint data with no active leg and preserved run resources/tools/status.

**Scope:** Add a v1 -> v2 DTO migrator using existing v1 validation and accepted legacy checkpoint entries. Set completed days from old currentDay, preserve last reached node/root seed/run ID, and initialize a safe non-reusing traversal sequence for future new legs. Preserve repeated node entries in order without guessing edge/from/day identities. Reject invalid legacy input through existing controlled error conventions.

**Non-goals:** No profile access/reset, route reconstruction from current graph, automatic file rewrite, new active leg, schema-default activation, or unknown-version migration.

**Dependencies:** `M3.11.20`.

**Allowed file area:** Proposed `Assets/Scripts/Core/Persistence/Mapping/RunStateV1Migration.cs`; existing `Assets/Tests/EditMode/PersistenceDtoTests.cs`.

**Acceptance criteria:** Synthetic v1 active/dead/won/max-value fixtures preserve evidence and yield a valid checkpoint. No fabricated leg/edge/segment/day appears. Invalid v1 fails without profile data in diagnostics; the next new leg starts the next day or rejects overflow unchanged.

**Test plan:** EditMode filter `HallowBlaze.Tests.EditMode.PersistenceDtoTests.RunV1Migration_PreservesCheckpointWithoutInventedTravel`.

**Save and compatibility impact:** Approved run-only migration; no reset or profile schema change.

**Required handoff:** Exact old -> new mapping and unrecoverable-run cases with profile-preservation obligation.

---

## `M3.11.22` - Read supported run schemas strictly

**Status:** `Done`
**Priority:** P0
**Related contract:** sections 21.4 and 27.1.

**Rationale:** Version dispatch belongs at parsing, before DTO materialization and before any player-file rewrite.

**Current behavior:** Default persistence accepts only the current v1 run schema; v2 mapper/migration are accepted in isolation.

**Expected outcome:** An explicit v2 reader decodes v2 or migrates supported v1, rejecting malformed/unsupported input deterministically.

**Scope:** Extend `PersistenceJsonSerializer` with a separately named travel-aware read entry point. Reuse strict one-document/duplicate-key/unknown-field validation and dispatch only supported run versions to accepted mapper/migrator. Leave default `DeserializeRun` and profile deserialization unchanged until cutover.

**Non-goals:** No filesystem recovery, default write/read activation, profile migration, permissive field dropping, or new parser/package.

**Dependencies:** `M3.11.21`.

**Allowed file area:** Existing `Assets/Scripts/Core/Persistence/PersistenceJsonSerializer.cs`; existing `Assets/Tests/EditMode/PersistenceDtoTests.cs`.

**Acceptance criteria:** V1/v2 fixtures read correctly; unknown version, duplicate/trailing JSON, missing travel fields, invalid IDs/progress/intro tags fail with controlled diagnostics. Bad input does not write or return a partially repaired run; profile reader behavior is identical.

**Test plan:** EditMode filter `HallowBlaze.Tests.EditMode.PersistenceDtoTests.TravelRunReader_DispatchesSupportedSchemasOrRejects`.

**Save and compatibility impact:** Explicit new reader only; no production storage switch yet.

**Required handoff:** Version/error dispatch matrix and proof that player/profile/default v1 paths were not activated or changed.

---

## `M3.11.23` - Write explicit v2 stable-boundary JSON

**Status:** `Done`
**Priority:** P0
**Related contract:** sections 21.4 and 27.2.

**Rationale:** Writing v2 should consume the verified mapper rather than reopen state/migration design.

**Current behavior:** The explicit travel-aware reader exists; default serialization still emits v1.

**Expected outcome:** A separately named write operation emits one strict v2 run document at supported stable boundaries.

**Scope:** Add only the explicit travel-aware writer to the existing serializer using the accepted v2 mapper/settings. Validate before encoding. Preserve ordered history/segments and nullable active leg; emit Pending/Consumed IDs exactly. Do not change default SerializeRun/profile methods yet.

**Non-goals:** No file storage, cutover, new DTO/mapper, intro UI, persistence transaction orchestration, or schema guessed from field presence.

**Dependencies:** `M3.11.22`.

**Allowed file area:** Existing `Assets/Scripts/Core/Persistence/PersistenceJsonSerializer.cs`; existing `Assets/Tests/EditMode/PersistenceDtoTests.cs`.

**Acceptance criteria:** Explicit output has v2 and all required authoritative fields, no stale node-route duplicate authority, and no Unity references. Reading it through the explicit reader preserves exact state/address inputs. Default v1/profile methods remain unchanged in this child.

**Test plan:** EditMode filter `HallowBlaze.Tests.EditMode.PersistenceDtoTests.TravelRunWriter_EmitsCompleteV2StableState`.

**Save and compatibility impact:** Explicit v2 writer exists; activation waits for the following integrated gate.

**Required handoff:** Synthetic v2 checkpoint/Pending/Consumed examples and exact writer/readback evidence.

---

## `M3.11.24` - Integrated migration and corruption regression

**Status:** `Done`
**Priority:** P0
**Related contract:** sections 21.4, 27.1, and 27.2.

**Rationale:** The default path must not switch until supported old/new documents prove complete round-trip behavior.

**Current behavior:** Explicit read/write/migration operations are accepted individually.

**Expected outcome:** One parameterized regression proves complete v1 migration and v2 boundary round-trip before production activation.

**Scope:** Add tests only to the existing DTO fixture, reusing accepted synthetic inputs and actual explicit reader/writer. Cover zero/max days, repeated legacy nodes, tools/resources/status, Pending/Consumed, intermediate cursor, complete history, restored traversal allocation, malformed fields/tags, and reconstructed address equality. No real file/profile directory is accessed.

**Non-goals:** No implementation repairs, extra fixture, default activation, storage transaction tests, or profile-version changes.

**Dependencies:** `M3.11.23`.

**Allowed file area:** Existing `Assets/Tests/EditMode/PersistenceDtoTests.cs` only.

**Acceptance criteria:** Explicit expected field/address comparisons pass in every valid case; bad cases reject with expected errors and no fabricated travel. Legacy migration plus v2 read/write is stable under a second round-trip. Report nonzero cases and no skips.

**Test plan:** EditMode filter `HallowBlaze.Tests.EditMode.PersistenceDtoTests.TravelPersistence_RoundTripsMigratesAndRejectsCorruption`.

**Save and compatibility impact:** Acceptance evidence for the upcoming v2 switch; no default file mutation.

**Required handoff:** Fixture/case count, exact mapping/error results, and stable address/sequence comparisons.

---

## `M3.11.25` - Activate the accepted run schema path

**Status:** `Done`
**Priority:** P0
**Related contract:** sections 21.4 and 27.1.

**Rationale:** Default schema activation is a small forwarding change after independent serialization acceptance.

**Current behavior:** Explicit v2 APIs are verified; normal SerializeRun/DeserializeRun still use v1.

**Expected outcome:** Existing normal run serializer entry points write v2 and read supported v1/v2 through the accepted operations.

**Scope:** Forward only normal run serialization/deserialization to the verified travel-aware writer/reader. Preserve profile serialization, public entry-point names, strict errors, and existing storage integration. Keep v1 DTO/version constants as historical migration inputs rather than relabeling v1 shape as v2. Existing callers and tests must compile; wider caller/schema assumptions become separately scoped prerequisites, not edits bundled here.

**Non-goals:** No mapper/migration repair, storage path/transaction redesign, profile schema, route flow cutover, or mass test rewrite.

**Dependencies:** `M3.11.24`.

**Allowed file area:** Existing `Assets/Scripts/Core/Persistence/PersistenceJsonSerializer.cs`; existing `Assets/Tests/EditMode/PersistenceDtoTests.cs`.

**Acceptance criteria:** Normal run output is v2; normal v1/v2 reads preserve approved state. Profile output remains its accepted version with identical data. Strict failure behavior is preserved; no v1 relabeling or double-migration occurs. Normal existing save caller APIs remain compatible.

**Test plan:** EditMode filter `HallowBlaze.Tests.EditMode.PersistenceDtoTests.DefaultRunSchema_UsesAcceptedV2WithoutProfileChange`.

**Save and compatibility impact:** Deliberate run-schema activation; old run support is the accepted migrator, not an approved reset.

**Required handoff:** Default entry-point/version evidence, profile invariance, and any separately accepted caller prerequisite references.

---

## `M3.11.26` - Verify isolated save-store recovery and profile preservation

**Status:** `Done`
**Priority:** P0
**Related contract:** sections 21.4 and 27.1.

**Rationale:** Run-only corruption/migration must not destroy persistent profile knowledge when exercised through real storage.

**Current behavior:** The v2 default codec is accepted; storage/recovery behavior with migrated travel data needs evidence.

**Expected outcome:** Existing save-store/lifecycle APIs round-trip v2/migrate supported v1 and reject unrecoverable run data while the isolated profile remains intact.

**Scope:** Add a focused storage regression using existing external temporary-root helpers and actual normal serializer/store APIs. Preserve profile bytes/knowledge, backup/failure behavior, Pending/Consumed/cursor data, and old checkpoint mapping. Test corrupt run recovery separately from valid profile load; do not add a new recovery policy or modify storage implementation in this test-only child.

**Non-goals:** No player directory, destructive cleanup of user saves, source repairs, new storage layer, UI/menu redesign, or world-version reset.

**Dependencies:** `M3.11.25`.

**Allowed file area:** Existing `Assets/Tests/EditMode/PersistenceStorageTests.cs` only.

**Acceptance criteria:** Valid current/legacy run files yield expected state; invalid run data produces the existing controlled recovery result and cannot erase/overwrite the valid profile. Pending/Consumed/address reconstruction survives disk round-trip. Fixture temporary data is isolated/cleaned by existing ownership conventions.

**Test plan:** EditMode filter `HallowBlaze.Tests.EditMode.PersistenceStorageTests.TravelRunRecovery_PreservesProfileAndStableBoundary`.

**Save and compatibility impact:** Evidence for safe run-only migration/recovery; no profile schema change.

**Required handoff:** Actual storage results, isolated location, preserved profile comparison, and recoverable versus rejected run cases.

---

## `M3.11.27` - Assert the complete route-leg transition sequence

**Status:** `Done`
**Priority:** P0
**Related contract:** sections 16, 27.2, and 27.9.

**Rationale:** Checkpoint, segment cursor, day, intro status, and history must stay consistent across several operations, not merely pass isolated setters.

**Expected outcome:** Fresh runs match explicit expected state after departure, intro consumption, intermediate advancement, and final arrival.

**Scope:** Add a test-only sequence through the accepted public State/Session APIs. Assert every authoritative travel field, unchanged resources/tools, ordered history, and independent owners. Repeat intro consumption and reject invalid advancement without partial effects.

**Non-goals:** No diagnostic snapshot/hash, replay format, source repair, production travel, or private-field reflection.

**Dependencies:** `M3.11.26`, `M3.10`.

**Allowed file area:** Shared `Assets/Tests/EditMode/RouteLegTests.cs` only.

**Acceptance criteria:** Each transition has a concrete expected checkpoint/day/cursor/leg/intro/history result. Rejections preserve the entire relevant state; repeated intro consumption is idempotent. Fresh runs share no mutable travel state.

**Test plan:** Planned EditMode filter `HallowBlaze.Tests.EditMode.RouteLegTests.TravelSequence_PreservesExplicitBoundaryState`.

**Save and compatibility impact:** No implementation change; accepted v2 persistence is exercised by later scenario cards.

---

## `M3.11.28` - Assert address identity across traversals and segments

**Status:** `Done`
**Priority:** P0
**Related contract:** sections 16 and 27.2.

**Rationale:** Equal node/day or board seed must not make distinct traversals or route segments interchangeable.

**Scope:** Add explicit address/seed/equality cases for parallel edges, repeated traversal, two segments in one day, checkpoint mode, and generation configuration. Permute only unordered catalogue input; preserve semantic route order and use the accepted address factory.

**Non-goals:** No replay document, new seed algorithm, source repair, or generator implementation.

**Dependencies:** `M3.11.27`, `M3.11.15`.

**Allowed file area:** Shared `Assets/Tests/EditMode/RouteLegTests.cs` only.

**Acceptance criteria:** Fixed contexts reproduce the approved address/seed vectors. Distinct full identities remain unequal even when their seeds coincide; partial/foreign associations fail explicitly. Test expectations enumerate every address field.

**Test plan:** Planned EditMode filter `HallowBlaze.Tests.EditMode.RouteLegTests.AddressedContexts_PreserveExplicitIdentityAndSeed`.

**Save and compatibility impact:** None; portable context encoding remains deferred to M9.7.

---

## `M3.11.29` - Assert save/load continuation at travel boundaries

**Status:** `Done`
**Priority:** P0
**Related contract:** sections 21.4, 27.2, and 27.9.

**Rationale:** A resumed route must continue from its saved segment and intro status rather than allocating a new traversal or replaying an already consumed transition.

**Scope:** Round-trip checkpoint/Pending/Consumed/intermediate/completed contexts with the accepted v2 mapper and isolated storage helpers, then perform the next permitted operation. Compare each field and operation result to explicit expectations and an independently prepared equivalent run.

**Non-goals:** No new mapper/schema, portable replay, canonical diagnostic hash, production orchestration, or real profile access.

**Dependencies:** `M3.11.28`, `M3.11.26`.

**Allowed file area:** Shared `Assets/Tests/EditMode/RouteLegTests.cs` only.

**Acceptance criteria:** Full identity, cursor/day/intro/history/resources/tools survive save/load; the next transition occurs exactly once. Source and restored owners are independent, and storage stays isolated from player files.

**Test plan:** Planned EditMode filter `HallowBlaze.Tests.EditMode.RouteLegTests.SavedTravel_ContinuesFromExplicitBoundary`.

**Save and compatibility impact:** Validation of accepted v2 behavior, not a diagnostic wire-format change.

---

## `M3.11.30` - Assert free rejection of foreign or stale outcomes

**Status:** `Done`
**Priority:** P0
**Related contract:** sections 21.4 and 27.2.

**Rationale:** An old board's callback must never advance the current leg, duplicate arrival, or overwrite its persisted boundary.

**Scope:** In a test-only matrix, change run/leg/edge/segment/day/generation context one field at a time and resubmit already consumed outcomes. Call the accepted production guard/factory seam; compare travel, resources, history, and isolated save evidence before and after rejection.

**Non-goals:** No new guard, replay codec, source repair, scene flow, or real player files.

**Dependencies:** `M3.11.29`, `M3.11.16`.

**Allowed file area:** Shared `Assets/Tests/EditMode/RouteLegTests.cs` only.

**Acceptance criteria:** Every foreign/stale input is rejected before any transition or save effect; valid current input produces its explicit one-time result. Failure context names the altered identity field.

**Test plan:** Planned EditMode filter `HallowBlaze.Tests.EditMode.RouteLegTests.ForeignOrStaleOutcome_PreservesCurrentTravel`.

**Save and compatibility impact:** No format change; invalid outcomes cannot publish a checkpoint.

---

## `M3.11.31` - Addressed save and local-turn scenario regression

**Status:** `Done`
**Priority:** P0
**Related contract:** sections 16, 27.2, and 27.9.

**Rationale:** One final bounded cross-case regression must connect persisted travel identity with concrete local turn outcomes, without inventing a portable replay system.

**Current behavior:** Travel state, v2 persistence, addresses, and focused boundary scenarios are individually accepted.

**Expected outcome:** Equivalent persisted travel context produces explicit expected local turn results while distinct traversal/segment/intro/progress values remain distinct.

**Scope:** Add one test-only matrix using accepted persistence/address factories, the real turn controller/batch adapter, and independent owners per case. Cover parallel edges, repeat traversal IDs, two segments at one day, Pending/Consumed, and v1-to-checkpoint migration. Execute a short authored command sequence after round-trip and assert positions, resources, events, cadence, and address at each boundary. Permute only unordered catalogue/enemy input, not semantic route or command order.

**Non-goals:** No source repairs, new fixture, scene travel, intro rendering, generator/large-seed gate, snapshot codec, or canonical state hash.

**Dependencies:** `M3.11.30`, `M3.11.26`, `M3.10`.

**Allowed file area:** Shared `Assets/Tests/EditMode/RouteLegTests.cs` only.

**Acceptance criteria:** Explicit expected addresses/seeds/state/results survive valid persistence round-trips and fresh command sequences. Different identity/progress/intro values cannot be silently dropped. Rejected commands preserve resources and retained plans. Failures identify seed/run/leg/edge/segment/case and command index.

**Test plan:** Planned EditMode filter `HallowBlaze.Tests.EditMode.RouteLegTests.AddressedTravel_PreservesExplicitTurnOutcomesAfterLoad`.

**Save and compatibility impact:** Evidence for v2 compatibility, with no real player/profile access. Portable replay coverage remains deferred to M9.7.

**Required handoff:** Matrix/case counts, explicit intermediate outcomes, and accepted save-version boundaries.

---

## `M3.11.32` - Lead-owned route/address integration gate

**Status:** `Done`
**Priority:** P0 architecture gate
**Related contract:** sections 21.4, 22, and 27.1-27.2.

**Acceptance (2026-10-14):** Full EditMode `635/635`, production-focused PlayMode `39/39`, and final self-review passed. The owner's explicit combined-role instruction replaces this card's independent-review steps for this task only; no independent review is claimed. [Integration evidence and M3.12 prerequisites](Validation/M3.11RouteAddress.md).

**Rationale:** Shared State/Session/Persistence compatibility changes require a final independent integration check after focused child acceptance.

**Current behavior:** Child-level validation exists; umbrella-wide regression/ownership/migration evidence is not yet consolidated.

**Expected outcome:** The Lead accepts the foundation only with fresh full EditMode, production guard evidence, complete field/compatibility mapping, and explicit remaining M3.12 work.

**Scope:** After the implementation writer finishes, run the repository's verified full EditMode gate and focused PlayMode production identity test, inspect fresh reports for real counts/results, and perform independent review. Write one report with state diagram, field/owner/day/cursor/intro tables, authored segment registry, fixed seed vectors, v1->v2 mapping, actual profile-preservation/storage evidence, foreign-address matrix, and explicit travel/turn scenario evidence. Confirm no production leg/Day UI flow was silently activated and list the contract-alignment prerequisite for M3.12. Portable replay/hash is not part of this gate.

**Non-goals:** No implementation rescue, scene/prefab changes, player-save cleanup, documentation rewrite of M3.12, or acceptance from an agent claim without executable reports.

**Dependencies:** `M3.11.31`.

**Allowed file area:** Proposed Lead-owned `Docs/Validation/M3.11RouteAddress.md` only; test reports/logs remain outside the Unity project.

**Acceptance criteria:** Full EditMode and focused PlayMode identity gate actually pass with nonzero expected counts and no required skips; independent review passes. All field/compatibility/migration requirements have evidence. Player profile remains untouched; new code does not introduce State-to-World/Unity coupling. M3.12 still owns production leg/segment/discovery/save/intro orchestration and must adopt pre-render Consumed semantics before Ready.

**Test plan:** One Lead integration gate: fresh full EditMode, `HallowBlaze.Tests.PlayMode.BoardRuntimeStartupTests.ForeignBoardAddress_CannotReachProductionOutcomeEffects`, report inspection, and independent final review.

**Save and compatibility impact:** V2 activation is accepted only with explicit run migration/profile-preservation evidence; no approved reset.

**Required handoff:** Report link, actual command/filter/count/results, review verdict, complete ownership/migration/identity evidence, and the exact bounded prerequisites remaining for M3.12.

---

## `M3.12` — Multi-board route flow and immersive Day transition

**Status:** `Done` - accepted 2026-10-14 after Lead implementation and mechanical validation; the owner explicitly waived independent review for this task after both native `reviewer` invocations returned no response. No independent Reviewer PASS is claimed.
**Priority:** P0 architecture gate
**Related contract:** sections 5, 7.3, 7.5, 8, 18, and 27.2.

**Rationale:** A correct data model is not enough if route selection still teleports to the destination or every local exit reopens the atlas. One owner must advance segment, day, discovery, persistence, and presentation in the accepted order.

**Behavior at ticket entry:** `WorldMapService.ChooseRoute()` immediately advanced `RunState` to the target node, marked the edge `Traversed`, incremented day, and checkpointed. Any active board represented that reached node; its exit opened route choice. The accepted implementation below replaces that flow.

**Expected outcome:** A dedicated travel service starts a persisted route leg with a `Pending` intro, durably checkpoints `Consumed` before rendering `Day N` with gameplay input blocked and HUD hidden, enters each stable segment in order, and treats intermediate exits as continuation. Crash recovery has at-most-once intro semantics: an interrupted consumed intro may be skipped, never repeated. Only the final exit reaches the destination, marks discovery, completes the travel entry, checkpoints the leg, and opens route choice.

**Required flow:**

```text
Reached checkpoint + chosen edge
→ persist ActiveRouteLegState
→ persist Consumed before rendering Day N with gameplay HUD hidden
→ load segment 1 ... segment N
→ intermediate ExitReached: checkpoint next segment, no atlas and no day increment
→ final ExitReached: complete leg, Traversed + Visited, persist, open atlas
```

**Scope:** Add `RouteTravelService` or equivalent focused owner; adapt session flow and route selection; checkpoint at leg start, after the one-time Day transition is consumed, and at each stable between-board boundary; display the full-screen transition; keep route queries in the map service/read model; update summaries needed to distinguish completed days from death during a day.

**Non-goals:** No historical resource aggregation, tool-source icons, final route-choice redesign, biome expansion, landmark content, bag, quick pockets, or mid-board snapshot.

**Dependencies:** `M3.11`, `M3.6`, and the accepted persistence/lifecycle from M1/M2.

**Allowed file area:** Core Travel/Session/World/State/Persistence, atlas route-flow adapter, Day transition presentation, focused scenes/prefabs only when explicitly allowlisted, and tests.

**Acceptance criteria:**

- choosing an edge starts but does not complete it;
- the destination node remains unreached and the edge untraversed through every intermediate segment;
- segment exits advance exactly once and cannot be replayed or double-saved;
- the last exit commits destination `Visited` and edge `Traversed` once, then opens route choice;
- all boards in one leg show the same day number and the next leg increments it exactly once;
- `Day 1` appears before the first leg, never `Day 0`, and the transition hides health/resource/tool HUD;
- `Continue` with `Pending` consumes/checkpoints before showing the transition, while `Continue` with `Consumed` restores the same segment without replaying it; no path renders the intro or enables gameplay input before `Consumed` is durably checkpointed;
- different edges may contain different positive segment counts without code changes.

**Test plan:** EditMode state-machine and idempotency matrix; PlayMode two- and five-segment legs, death on an intermediate segment, final arrival, duplicate outcome, route choice, HUD-hidden Day transition, restart/`Continue` from both `Pending` and `Consumed`, crash injection around the pre-render checkpoint, and animations disabled; full lifecycle regression.

**Save and compatibility impact:** Uses the M3.11 run schema and writes only stable completed boundaries. Mid-board resume remains deferred; a restart of the current board must keep the same segment address and must not duplicate leg progress.

**Required handoff:** Travel sequence diagram, checkpoint matrix for start/intermediate/final/death/continue, screenshots of Day transition with hidden HUD, and proof that atlas discovery changes only on final arrival.

### Acceptance (2026-10-14)

The owner assigned implementation and Lead validation to the same agent, initially retaining independent Reviewer acceptance. After both Reviewer invocations failed, the owner explicitly authorized acceptance without that review on 2026-10-14. This exception applies only to M3.12 and does not change the review policy for later tasks. Clean baseline: Git root `D:/Repos/HallowBlaze`, branch `M3/12JourneyIsTheWay`, `HEAD` `8a2594a9bf03625c8b5e5c28c8505f33fb57fcf8`. Branch and HEAD remain unchanged; no staging, commit, or push was performed.

`RouteTravelService` uses the accepted M3.11 state transitions rather than a second travel ledger. The production owner starts at a reached checkpoint with the atlas, creates addressed boards only during an active leg, and routes intermediate exits to the next segment. Final arrival first saves run history, then reconciles profile discovery; that durable history also repairs a crash between the two saves. `RetryTravelCheckpoint` retries a blocked boundary without another turn or a duplicate arrival save. Failed run checkpoints restore the previous travel state. Restarted addressed boards use the same address/seed and their own start position. Run summaries and local scores count completed days, not death during an active day.

```text
Reached checkpoint / atlas
   -> chosen edge -> save Pending leg
   -> save Consumed -> show Day N with HUD/input hidden
   -> addressed segment -> one guarded ExitReached
          intermediate -> save next segment -> reload without intro/atlas/day change
          final -> save arrival/history -> save Visited/Traversed -> atlas
Continue -> restore exact boundary -> Pending consumes before render / Consumed skips intro
```

| Boundary | Run checkpoint | Profile / presentation | Failure and recovery |
| --- | --- | --- | --- |
| Route start | Pending leg, unique traversal ID, segment 1 | No destination arrival or traversal discovery | Failed save restores checkpoint/allocator; identical route retry |
| Day intro | Consumed before rendering | Day 1 or later; HUD/input blocked until presentation completes | Failed save keeps Pending and no render/input; crash after Consumed skips intro |
| Intermediate exit | Next stable segment, unchanged day/checkpoint/history | No atlas, Visited, or Traversed | Failed save restores current address; retry does not resolve another turn |
| Final exit | Arrival, completed day and one history entry | Reconcile Visited/Traversed, then atlas, including a node with no outgoing road | Profile retry does not save arrival again; fresh-session recovery uses durable history |
| Death during a leg | Existing lifecycle closes/removes run | One terminal profile summary with completed days only | No destination/traversal success; no route choice |
| Continue / board restart | No mid-board snapshot or extra progress | Same address, seed and starting layout; Consumed intro not repeated | Unsaved board actions return to the same saved boundary |

Final Lead-owned Unity `6000.3.21f1` validation on this source candidate:

```powershell
unity test "D:\Repos\HallowBlaze\HallowBlaze" --mode EditMode --output "$env:TEMP\HB-M312-final-editmode-20261014.xml" -- -nographics -logFile "$env:TEMP\HB-M312-final-editmode-20261014.log"
unity test "D:\Repos\HallowBlaze\HallowBlaze" --mode PlayMode --output "$env:TEMP\HB-M312-final-playmode-20261014.xml" -- -logFile "$env:TEMP\HB-M312-final-playmode-20261014.log"
```

Fresh XML confirms **EditMode 640/640 Passed** and **graphics-enabled PlayMode 109/109 Passed**, with zero failed, skipped, or inconclusive cases. Coverage includes two/five-segment production travel on the sole controller/presenter, final-only discovery, duplicate/foreign outcomes, Pending/Consumed Continue, failed start/intro/segment/profile checkpoints, partial-day death, final run-before-profile crash recovery, real scene/menu lifecycle, and repeated Continue layout identity. The real Main-scene intro test verifies hidden Food/Health, durable Consumed, blocked input, nonblank camera/canvas pixels, and HUD release. Its external capture is `$env:TEMP/HB-M312-Day1-640x480.png`; actual runner size was 640x480, not a claimed larger viewport. No user-run manual smoke is claimed.

`git diff --check` passed; editor diagnostics have no new errors and retain only the pre-existing `FindObjectsOfType` deprecation warning in a lifecycle helper. The only new asset is the travel service with Unity-generated metadata. Scenes, prefabs, packages, settings, save formats, AI rules, and protected agent configuration have no candidate changes. Future observation aggregation, generator, inventory, and portable replay remain outside this task.

Both native invocations of the configured `reviewer`, without a model override or configuration edit, returned `Sorry, no response was returned`. There is **no independent review verdict**. The owner explicitly waived this acceptance blocker on 2026-10-14 and accepted the mechanically validated implementation; neither a Reviewer PASS nor an independently performed review is claimed. This documentation-only closeout changes no source or test behavior and does not require rerunning the recorded Unity gates. M3.12 is accepted; M4 may begin as a separately assigned task with its normal preflight and review requirements.

### Bramka M3

M3 is complete when each input creates at most one command, rejected actions are free, accepted actions resolve one full turn, intents are locked and readable, authored command scenarios match explicit expected state/events on fresh runs, and a variable-length route leg advances through stable board addresses without changing day or discovery until final arrival. Portable replay and canonical diagnostic hashes are deferred to M9.7 and do not block this gate.

---

# M4 — Generator, hałas i drugi archetyp zombie

---

## `M4.1` — Niezależne strumienie deterministycznego RNG

**Status:** `Done` - accepted 2026-10-14 with owner-authorized Lead-only implementation, validation, and self-review. No independent Reviewer verdict is claimed.
**Priorytet:** P0  
**Powiązany kontrakt:** sekcja 16.

**Rationale:** Globalny `UnityEngine.Random` sprawia, że dodatkowy efekt kosmetyczny może zmienić układ następnej planszy. Nazwane strumienie izolują świat, run, planszę, puzzle i kosmetykę.

**Obecne zachowanie:** New runs use versioned PCG32 layout streams and separately addressed board cosmetics. Schema v1/v2 runs retain their original seeded layout adapter through explicit migration. Sound variation remains cosmetic-only global Unity RNG.

**Oczekiwany rezultat:** Czysty provider tworzy powtarzalne strumienie z root seed oraz stabilnego stream ID; logika domenowa nie wywołuje `UnityEngine.Random`. Gameplay streams include stable-addressed `route-supply`, `board-layout(edgeId, segmentId)`, and authored feature/source placement; cosmetic randomness remains isolated.

**Zakres:** Algorytm/abstrakcja RNG, derivation seedów, API zakresów bez modulo bias, stan/debug label i test vectors.

**Non-goals:** Bez kryptografii, zabezpieczenia seedów przed graczem, daily run i zmiany kosmetycznego RNG poza potrzebnym adapterem.

**Zależności:** Bramka M3.

**Dozwolony obszar plików:** `/Assets/Scripts/Core/Random/**`, adaptery obecnej generacji, testy.

**Kryteria akceptacji:** Ten sam root/stream daje tę samą sekwencję; pobranie z kosmetyki nie zmienia board stream; zakresy są udokumentowane; brak globalnego RNG w zmigrowanym gameplayu; two route segments never alias a gameplay stream merely because they share node/day context.

**Plan testów:** Fixed vectors, stream independence, range boundaries, and explicit M3 command-scenario regression. Portable replay integration is conditional on M9.7 acceptance.

**Wpływ na save i kompatybilność:** Run DTO przechowuje root seed oraz identyfikatory/wersję algorytmu niezbędne do odtworzenia granicy planszy.

**Wymagany handoff:** Schemat derivation oraz repo-wide lista pozostałych dozwolonych wywołań `UnityEngine.Random`.

### Acceptance (2026-10-14)

The owner explicitly assigned this task to the Lead alone because Developer and Reviewer were unavailable. Implementation, validation, and final self-review use that task-specific authorization; it does not waive review for future tasks. Clean baseline: Git root `D:/Repos/HallowBlaze`, branch `M3/12JourneyIsTheWay`, `HEAD` `75eadf0ca0106b5b7ed9845bdf541cbfec385c7e`. No branch, staging, commit, or push was performed.

`HallowBlaze.Core.Random` is an engine-free assembly. `RandomStreamProvider` creates caller-owned cursors; recreating the same ID restarts rather than sharing mutable state. Algorithm `hallowblaze.pcg32`, version `1`, freezes PCG32 XSH-RR, initialization, stream encoding, and seed derivation. `DebugLabel`, `State`, `Increment`, and raw `DrawCount` expose diagnostics without introducing mid-board persistence or portable replay.

Derivation is frozen as follows:

```text
StreamId = concatenate UTF-8-byte-length ":" stable-part for purpose and each ordered identity part
seed     = FNV-1a64(frame("hallowblaze.random.seed.v1"), frame(algorithm ID), Int32(version), Int32(root), frame(StreamId))
sequence = FNV-1a64(frame("hallowblaze.random.sequence.v1"), frame(algorithm ID), Int32(version), Int32(root), frame(StreamId))
increment = (sequence << 1) | 1
PCG initialization: state = 0; step; state += seed; step
```

`frame` uses an Int32 UTF-8 byte length followed by the bytes. Binary Int32 fields are little-endian; identity numbers use invariant decimal formatting; hash and PCG arithmetic wrap at 64 bits. FNV-1a64 uses offset `14695981039346656037` and prime `1099511628211`; PCG uses multiplier `6364136223846793005`. Initialization draws are excluded from `DrawCount`. Independent BigInteger reference vectors freeze positive and negative root-seed cases.

| Stream responsibility | Stable identity |
| --- | --- |
| `board-layout` / `cosmetic-board` | purpose, segment mode, run, leg, edge, segment, day, configuration ID/version, frozen M3 board seed |
| Checkpoint compatibility | purpose, checkpoint mode, run, reached node, day, frozen checkpoint seed |
| `route-supply` | purpose, run, leg, edge; intentionally leg-wide, not a node/day or segment-index key |
| `authored-placement` | purpose, full layout ID, authored feature ID, source ID |
| World/profile, run, puzzle | separately framed purpose and stable owner/content IDs through the same provider |

Route supply and authored placement have tested identity APIs; their content/allocation algorithms remain in later M4 cards. Different segments remain distinct even when node/day and the 32-bit board seed match. Existing M3 FNV-1a32 address/checkpoint seed encodings and fixed vectors are unchanged.

`NextInt` uses `[minimum, maximum)`; `NextIntInclusive` includes both bounds and supports the complete Int32 range. Rejection sampling removes modulo bias. Invalid ranges do not consume a draw. `NextUnitDouble` returns a 53-bit value in `[0, 1)` with two raw draws. These contracts are documented at the owning APIs.

Run schema `3` persists the root seed plus `randomAlgorithmId` and `randomAlgorithmVersion`, together with existing stable travel inputs. Readers accept v1/v2/v3; v1/v2 import `hallowblaze.legacy-system-random`, version `1`, and preserve the original `System.Random(BoardSeed)` layout draw order after re-saving as v3. Reset/new run selects current PCG32. Missing, coerced, and unknown algorithm metadata is rejected; future run schemas cannot downgrade through an older backup. Loading does not rewrite old files, and profile schema/data is unchanged.

Remaining permitted global Unity RNG use in project-authored C#:

- `Assets/Scripts/SoundManager.cs:82-83`: cosmetic clip/pitch selection only; neither result enters domain or generation.
- `Assets/Tests/PlayMode/BoardRuntimeStartupTests.cs`: the RNG regression saves/restores global state, seeds it, and consumes extra draws to prove production generation is unaffected.
- `Assets/Tests/PlayMode/M1OwnershipPersistenceContractPlayModeTests.cs`: existing isolation/Continue tests save/restore global state and vary it between board recreations.

Production `BoardManager` and domain code contain no global Unity RNG calls. Its independent board-cosmetic stream also makes full view layout repeatable while cosmetic prefab changes leave authoritative entities unchanged.

Final Unity `6000.3.21f1` gates passed: full EditMode **657/657** and graphics-enabled PlayMode **111/111**, with zero failed, skipped, or inconclusive cases. Coverage includes fixed vectors, unbiased boundary/rejection checks, independent stream scopes, all stable-boundary migrations/resets/corruption checks, M3 explicit command scenarios, production layout/cosmetic isolation, preserved legacy placement, real Main-scene lifecycle, and repeated Continue. XML/logs remain outside the project. Automated scene smoke passed; no user-run manual smoke or independent review is claimed. Scenes, prefabs, packages, settings, and protected agent configuration are unchanged.

---

## `M4.2` — `BoardBlueprint` i konfiguracja budżetu

**Status:** `Done` - accepted 2026-10-14 with owner-authorized Lead-only implementation, validation, and self-review. No independent Reviewer verdict is claimed.
**Priorytet:** P0  
**Powiązany kontrakt:** sekcje 7.2, 8, 16 i 17.

**Rationale:** The generator must produce inspectable data before Instantiate. The blueprint feeds validation, state construction, tests, and presentation; future M9.7 may consume its accepted export APIs without making replay a generator prerequisite.

**Obecne zachowanie:** `BoardManager` losuje oraz natychmiast tworzy GameObjecty, a trudność wynika głównie z dnia/liczby zombie.

**Oczekiwany rezultat:** Niemutowalny `BoardBlueprint` opisuje rozmiar 8×8, start, exit, warstwy, spawn points i metadane seed/config; `BoardGenerationConfig` opisuje budżet sytuacji. The blueprint carries its `BoardAddress`, stable generic item-definition/source IDs, and a read-only initial resource manifest grouped by resource family.

**Zakres:** Typy danych, validation-friendly construction, mapping do `BoardState` oraz tymczasowy exporter istniejącej planszy do porównań. Define the generic item spawn seam without implementing carried inventory or atlas persistence; do not grow `AutomaticFoodReward` into the final item model.

**Non-goals:** Bez algorytmu generacji, presenter instancjonującego cały content, większych map i balansu finalnego.

**Zależności:** `M4.1` i `M3.2`.

**Dozwolony obszar plików:** Core Generation/Board, GameData configs, tests.

**Kryteria akceptacji:** Blueprint nie zawiera GameObjectów; jest deterministycznie porównywalny/haszowalny; nie może mieć duplikatu start/exit; konfiguracja nie opiera trudności wyłącznie na rozmiarze/liczbie zombie; every item/source entry has one stable identity and the resource manifest is derived from blueprint data rather than maintained as a second mutable total.

**Plan testów:** EditMode construction, round-trip blueprint→state, hash i invalid examples.

**Wpływ na save i kompatybilność:** A future M9.7 diagnostic capture may use the blueprint, but normal between-board saves do not store it. No portable replay format is required here.

**Wymagany handoff:** Przykład jednego blueprintu i mapping pól budżetu na zamierzoną presję.

**Accepted scope (2026-10-14):** Engine-free immutable blueprints/configs, full board identity, deterministic value comparison/fingerprints, independent state construction, transitional state export, generic item/source identities, and derived initial resource manifests. The existing layered exit exports as one logical exit without becoming a resource item. Generation, gameplay, saves, and presentation are unchanged; full EditMode validation and Lead self-review passed under the owner's task-specific combined-role authorization. The [data contract](BoardGeneration.md) documents an example, budget units, and the M4.3/M4.4 boundaries.

---

## `M4.3` — Walidator lokalnej planszy

**Status:** `Done` - accepted 2026-10-14 with owner-authorized combined Lead, Developer, and Reviewer implementation, validation, and self-review. No independent Reviewer verdict is claimed.
**Priorytet:** P0  
**Powiązany kontrakt:** sections 9, 14, 16, and 17.

**Rationale:** Losowa plansza musi gwarantować legalny start i osiągalne wyjście zanim gracz straci run. Walidator jest niezależny od algorytmu, aby sprawdzać też ręczne i landmarkowe blueprinty.

**Obecne zachowanie:** Osiągalność wynika pośrednio z bezpiecznego obwodu i nie jest dowodzona dla danych.

**Oczekiwany rezultat:** Czysty walidator raportuje out-of-bounds, konflikty warstw, brak start/exit, nieosiągalność bez opcjonalnego loot/tool, duplicate/unknown item or fixed-source IDs, and critical-budget violations.

**Zakres:** Reachability dla podstawowych reguł, lista wszystkich błędów z kontekstem, metryki ścieżki i branching.

**Non-goals:** Bez pełnego solvera tur z zombie, automatycznej poprawy, oceny „fun” i landmark mechanics jeszcze nieistniejących.

**Zależności:** `M4.2`.

**Dozwolony obszar plików:** Core Generation/Validation, test fixtures.

**Kryteria akceptacji:** Poprawna plansza przechodzi; każdy błąd ma test; wymagane wyjście jest osiągalne bez losowego narzędzia; stable item/source identities are unique and resolvable; komunikat zawiera pełny board address/seed/config, gdy dostępne.

**Plan testów:** EditMode dla ręcznych dobrych/złych blueprintów, granic i metryk.

**Wpływ na save i kompatybilność:** Brak.

**Wymagany handoff:** Katalog reguł walidacji i znane ograniczenia względem przyszłego dynamicznego AI.

**Accepted scope (2026-10-14):** Engine-free ordinary-board validation for constructed blueprints and raw candidates, sharing structural rules with blueprint construction. Reports aggregate reproducible address/seed/config errors and detached cardinal path/branch/resource/opening metrics. An explicit immutable catalog resolves entity/item/fixed-source identities and current Shambler rules. Checks cover every required executable exit without optional loot/tools, critical inclusive budgets, legal spawns, initial locked-intent safety, and the legacy fully walkable perimeter. The [rule catalog and limitations](BoardGeneration.md#validation-rule-catalog) distinguish static reachability and initial threats from future dynamic-AI/landmark solving. Focused EditMode **138/138** (validator **78**, blueprint regression **60**), full EditMode **795/795**, and graphics-enabled PlayMode **111/111** passed with zero failed, skipped, or inconclusive cases. Lead self-review passed under this task's explicit combined-role authorization; no independent review is claimed. Generation/presentation integration remains M4.4; saves, gameplay, RNG algorithms, scenes, prefabs, packages, settings, and protected agent configuration are unchanged.

---

## `M4.4` — Generator model-first zwykłej planszy 8×8

**Status:** `Done` - accepted 2026-10-14 with owner-authorized combined Lead, Developer, and Reviewer implementation, validation, and self-review. No independent Reviewer verdict is claimed.
**Priorytet:** P0  
**Powiązany kontrakt:** sekcje 7.2, 8, 16 i Appendix A.

**Rationale:** Docelowa różnorodność ma pochodzić z decyzji/topologii, nie z wydłużania mapy lub automatycznie bezpiecznej ramki. Generacja danych przed widokiem umożliwia walidację i deterministyczność.

**Behavior before this task:** M4.1 already replaced global gameplay RNG with addressed streams. The legacy generator still reserved a free perimeter and coupled placement to `Instantiate` before runtime composition.

**Oczekiwany rezultat:** Dla request/config/seed generator zwraca blueprint 8×8 bez gwarantowanego bezpiecznego obwodu, z legalnym startem, exit i kontrolowaną topologią. Item spawns are generic content instances and expose deterministic initial counts by resource family without writing to profile/atlas state.

**Zakres:** Pierwsza rodzina zwykłej planszy, podstawowe terrain/obstacles/items/enemies, jawne fazy generacji i adapter prezentacji blueprintu. Legacy automatic-food mapping may remain an adapter, but generated data uses stable item definitions.

**Non-goals:** Bez biomów finalnych, landmarku, pełnego tool contentu, większych rozmiarów i ręcznego „naprawiania” GameObjectów po walidacji.

**Zależności:** `M4.1`–`M4.3`.

**Dozwolony obszar plików:** Core Generation, `BoardManager` jako fasada/presenter, configs, testy i jawne prefaby tylko do mapowania widoku.

**Kryteria akceptacji:** Ten sam input daje identyczny blueprint; każdy wynik przechodzi walidator; outer ring może zawierać meaningful terrain/obstacles, ale start nie jest unfair; prezentacja nie zmienia danych; generic item instances and the derived resource manifest are deterministic for the full board address.

**Plan testów:** Snapshot determinism, set znanych seedów, PlayMode blueprint→widok i porównanie liczby/pozycji encji.

**Wpływ na save i kompatybilność:** Run przechowuje seed i config ID, nie pełny środek planszy.

**Wymagany handoff:** Fazy algorytmu, przykładowe blueprinty i lista usuniętych użyć globalnego RNG.

**Accepted scope (2026-10-14):** Engine-free single-candidate ordinary 8x8 generation with full-address PCG32 identity, reserved south-to-north route/opening, perimeter/interior obstacles, separated current enemies, generic reachable items and derived resource counts. The independent M4.3 validator admits every published result; unsupported joint budgets return explicit reproducible rejection rather than hidden relaxation or retry. Production `BoardManager` builds views from the blueprint, retains entity IDs and catalog rules through direct state composition, isolates cosmetic RNG, and publishes atomically. All 45 prototype segment IDs/order remain stable and now select `ordinary.board.v1/1`; existing active legacy legs retain their exact saved address/seed/layout, including imported legacy-RNG future-leg compatibility. Unknown generation identities remain rejected. Save schemas and profile/atlas state are unchanged. [Algorithm phases, presets, checked examples, RNG audit and limits](BoardGeneration.md#m44-ordinary-generation) are documented. Focused generator/composer EditMode **46/46**, travel EditMode **38/38**, startup PlayMode **21/21**, full EditMode **827/827**, and graphics-enabled full PlayMode **115/115** passed with zero failed, skipped or inconclusive cases, including real Main-scene repeated Continue. Lead self-review passed under the owner's M4.4-specific combined-role authorization; no independent review or user-run manual smoke is claimed. M4.5 retries/fallbacks, M4.6 seed sweeps, final biomes, landmarks, tools and inventory remain out of scope. Scenes, prefabs, packages, settings and protected agent configuration are unchanged; Unity generated only metadata for new source/test files.

---

## `M4.5` — Ograniczone próby i poprawny fallback generatora

**Status:** `Done` - accepted 2026-10-15 under the owner's current autonomous implementation and self-review authorization. No independent Reviewer verdict is claimed.
**Priorytet:** P0  
**Powiązany kontrakt:** sekcja 16.

**Rationale:** Generator nie może wisieć ani wypuścić błędnej planszy, gdy losowy kandydat nie przechodzi walidacji. Limit i przygotowany fallback dają kontrolowany koszt oraz pewność ukończenia.

**Obecne zachowanie:** Brak formalnego protokołu generate → validate → retry → fallback i raportowania przyczyn.

**Oczekiwany rezultat:** Pipeline wykonuje skończoną liczbę deterministycznych prób, raportuje odrzucenia i używa poprawnego fallback blueprintu zgodnego z requestem.

**Zakres:** Orkiestrator prób, sub-seedy, telemetryka diagnostyczna, biblioteka minimalnych fallbacków i ich walidacja przy starcie/testach.

**Non-goals:** Bez nieskończonego retry, pobierania contentu, ukrywania fallback rate i automatycznego obniżania trudności runu bez komunikacji.

**Zależności:** `M4.4`.

**Dozwolony obszar plików:** Core Generation/Pipeline, GameData fallback, tests.

**Kryteria akceptacji:** Limit zawsze obowiązuje; ten sam input wybiera tę samą próbę/fallback; każdy fallback przechodzi walidator; fallback preserves any authored resource-band and fixed-feature requirements carried by the request; failure report contains full board address, seed, config, and concise reasons.

**Plan testów:** Wymuszony generator zawsze-fail, sukces na N-tej próbie, uszkodzony fallback oraz timeout/performance bound.

**Wpływ na save i kompatybilność:** The selected board seed/config stays in run-boundary data. Algorithm changes can change generated boards and require explicit generation/version identity; diagnostic format updates apply only after M9.7 acceptance.

**Wymagany handoff:** Maksymalna liczba prób, zasada sub-seedów i raport z wymuszonego fallbacku.

**Accepted scope (2026-10-15):** Engine-free bounded generate/validate/retry/fallback pipeline with eight production candidate calls and two versioned authored fallback templates, independent full-address/root-seed/attempt PCG32 sub-seeds, immutable attempt diagnostics, and explicit exhaustion without a blueprint. The generic API rejects limits above eight and libraries above eight; supplied builders are synchronous bounded project code, not interruptible plugins. Every returned result is independently validated against unchanged configuration/resource bands, complete address and optional exact feature/source/observability requirements. Corrupt fallback data and conflicting requirements cannot be silently published or relaxed. Production `BoardManager` exposes the accepted history, reports recovery and blocks startup on exhaustion. New prototype segments select `ordinary.board.v1/2`; saved ordinary version 1, legacy layouts, root seeds and Continue boundaries remain compatible without save-schema changes. [Bounds, sub-seeds, library, forced-fallback evidence and compatibility](BoardGeneration.md#m45-bounded-generation-pipeline) are documented. Focused pipeline EditMode **27/27**, travel EditMode **41/41**, startup PlayMode **23/23**, full EditMode **857/857**, and graphics-enabled full PlayMode **117/117** passed with zero failed, skipped or inconclusive cases. Self-review passed under the owner's current M4.5 autonomous instruction; no independent review, manual user smoke, production latency SLA or measured fallback-frequency claim is made. M4.6 large seed gates/metrics remain next; scenes, prefabs, packages, project settings and protected agent configuration are unchanged.

---

## `M4.6` — Testy 1 000/10 000 seedów i metryki trudności

**Status:** `Done` - accepted 2026-10-15 after Lead-owned mechanical validation and independent Reviewer PASS.
**Priorytet:** P0  
**Powiązany kontrakt:** sekcje 16, 17 i 22.

**Rationale:** Kilka ręcznych plansz nie ujawni rzadkich softlocków ani dryfu trudności. Batch test ma zatrzymać błędny generator przed produkcją contentu.

**Obecne zachowanie:** Nie ma automatycznej dystrybucji metryk ani rejestrowania seedów porażki.

**Oczekiwany rezultat:** Szybki test codzienny sprawdza co najmniej 1 000 seedów, milestone gate 10 000; raportuje reachability, długość/gałęzie ścieżki, gęstość przeszkód, presję, fallback rate, and resource-family supply per segment plus aggregate variance per edge fixture.

**Zakres:** Headless batch harness, limity czasu, histogramy/summary i zapis minimalnych failing cases poza źródłami.

**Non-goals:** Bez udowadniania „fun”, publicznej telemetrii, arbitralnego automatycznego balansu i ukrywania outlierów średnią.

**Zależności:** `M4.5`.

**Dozwolony obszar plików:** Tests/Generation, diagnostics/reporting, ignorowany output.

**Kryteria akceptacji:** 10 000 aktywnych seedów ma zero invalid/softlock; failure podaje reprodukowalny board address/seed; fallback rate mieści się w jawnym progu ustalonym przed testem; runtime jest zapisany; reports can later prove an authored rumor band is never violated and a guaranteed fixed source is present.

**Plan testów:** Dwa identyczne batch runy porównują summary/hash; celowo uszkodzona config dowodzi, że harness wykrywa problem.

**Wpływ na save i kompatybilność:** Brak; używa synthetic runs.

**Wymagany handoff:** Raport zbiorczy, wszystkie failing seeds i rekomendacja budżetu; bez selektywnego pomijania wyników.

**Accepted scope (2026-10-15):** Test-only headless seed harness over the unchanged published `ordinary.board.v1/2` pipeline. Daily 1,000-board and explicit milestone 10,000-board gates each execute twice and compare complete deterministic summaries/hashes, covering all 45 published segments, nine edges, days 1-10 and full production-derived board addresses. Predeclared limits are zero invalid/static-unreachable exits, at most 1% fallback usage, and 60/300 seconds per daily/milestone pass. Every failed/unexecuted case is retained externally with address/root seed/board seed/config/requirements/reasons/history; reports preserve all histogram bins, per-day topology/opening metrics, observed/total per-family segment supply and complete-traversal edge totals/population variance. Both milestone passes produced 10,000 distinct board seeds, zero invalid boards, zero static softlocks and zero fallbacks; elapsed times were **23.44 s / 21.17 s**, with identical hash `e2175d0edfa6b6a6562c2041c3adf01bbef83927cad5e38f3bf25b5fe8eaaf83`. Daily passes also matched with zero failures/fallbacks. Synthetic 2/5-segment fixtures prove exact authored resource bands and one hidden fixed source per traversal, while negative controls catch corrupt configurations, altered supply, lost sources, excess fallback use, partial traversals and timeout truncation. [Commands](Testing.md#m46-generation-gates) and [complete measurement summary, outliers, failing-seed outcome and budget recommendation](BoardGeneration.md#m46-seed-series-and-measurements) are documented. Focused harness **9/9**, daily gate **1/1**, explicit milestone gate **1/1**, and full EditMode **867 passed, 0 failed, 1 expected Explicit skip** passed; the skipped milestone test was run separately on final source. Independent Reviewer returned **PASS** with no material findings. PlayMode was not rerun for this test/diagnostic/documentation-only change; production code, budgets, saves, world content, scenes, prefabs, packages/settings and protected agent configuration are unchanged. Zero static softlocks is not a dynamic survival/full-run solvability or fun claim. Current budgets remain provisionally unchanged; M4.7 is next and M4.9/playtests retain the tactical-quality decision.

---

## `M4.7` — Hałas jako zdarzenie domenowe

**Status:** `Done` - accepted 2026-10-15 after Lead validation and independent Reviewer PASS.
**Priorytet:** P1  
**Powiązany kontrakt:** sekcja 12.

**Rationale:** Hałas ma połączyć narzędzia, trasę i manipulowanie zombie. Musi być tym samym zdarzeniem, które interpretuje AI i pokazuje UI, a nie tylko klipem audio.

**Obecne zachowanie:** Dźwięki nie tworzą jawnego, deterministycznego stanu rozgrywki.

**Oczekiwany rezultat:** Akcja może emitować `NoiseEvent` ze źródłem, pozycją, siłą/zasięgiem i czasem; query słyszalności jest deterministyczne i prezentowalne.

**Zakres:** Model hałasu, propagacja w podstawowym terenie, lifetime, events i prosta wizualizacja debug/UI.

**Non-goals:** Bez fizycznej symulacji akustyki, losowego perception check, finalnego audio mixu i reakcji Listenera.

**Zależności:** `M3.10` i `M4.4`.

**Dozwolony obszar plików:** Core Noise/Turns/Board, Presentation/Noise, tests.

**Kryteria akceptacji:** Ten sam event daje ten sam obszar; UI i AI czytają ten sam model; wygasanie jest jawne; brak ukrytego rzutu; sygnał jest czytelny bez audio.

**Plan testów:** EditMode range/obstacle/lifetime and explicit noise-command scenarios; PlayMode visual consistency. Portable replay coverage is conditional on M9.7 acceptance.

**Wpływ na save i kompatybilność:** Bieżący hałas jest BoardState i nie jest zapisowany między planszami.

**Wymagany handoff:** Reguła propagacji w jednym akapicie i screenshot/debug view dla kilku sił.

**Accepted scope (2026-10-15):** Board-owned immutable noise snapshots, deterministic orthogonal path-budget propagation around impassable ground/obstacles, and `NoiseEvent` carrying the exact hearing footprint. Configurable accepted movement/interaction emissions use prototype strengths 2/4 and lifetime 2; Wait is silent. Only pre-command noise ages after acceptance, before enemy execution/planning; rejected commands do not emit, age noise or change costs. Clone preserves the sequence with independent collections, and new boards start empty without save changes. A runtime-owned debug view reads the same cells, displays strength/lifetime without audio, and clears on terminal/replacement/disposal. [Propagation, lifetime, commands and external screenshot instructions](Testing.md#m47-domain-noise) document the rule and the rendered strengths 1/3/5. Final full EditMode **895 passed, 0 failed, 1 expected pre-existing Explicit skip** and graphics-enabled PlayMode **120/120** passed, including model **18/18**, command scenarios **10/10** and visual integration **3/3**; focused command-pipeline **31/31** and presentation regression **46/46** also passed. Independent Reviewer returned **PASS** with no material findings. The owner authorized autonomous Lead takeover after the initial local microtask failed; this is not a local-worker PASS or a waiver of independent review. No Listener, tool/axe balance, audio mix, generator, save format, scene/prefab, package/settings or protected agent configuration change. M4.8 owns Listener behavior.

---

## `M4.8` — Listener reagujący na ostatni słyszany hałas

**Status:** `Done` - accepted 2026-10-15 after Lead validation and independent Reviewer PASS across all implementation scopes.
**Priorytet:** P1  
**Powiązany kontrakt:** sekcje 11.3 i 12.

**Rationale:** Listener zmienia hałas z kary w narzędzie planowania: gracz może zaakceptować ryzyko albo zwabić zombie. Jego zachowanie musi pozostać proste do przewidzenia.

**Obecne zachowanie:** Istnieje tylko obecny typ przeciwnika; żaden archetyp nie ma jawnej pamięci celu hałasu.

**Oczekiwany rezultat:** Listener zapamiętuje ostatni słyszany, jednoznacznie wybrany hałas i planuje `Investigate`; przy braku sygnału używa jawnego `Wait`/fallback zachowania.

**Zakres:** Definition/state/planner Listenera, tie-break wielu hałasów, utrata celu, execution i presenter intentu.

**Non-goals:** Bez sight cone, ukrytego alert level, grupowej komunikacji, losowej percepcji i trzeciego archetypu.

**Zależności:** `M4.7` i `M3.9`.

**Dozwolony obszar plików:** Core Enemies/Noise, presentation mapping/prefab, tests.

**Kryteria akceptacji:** Reguła wyboru hałasu jest stabilna; `Investigate` wskazuje cel przed ruchem gracza; unieważniony intent nie replanowuje; gracz może w teście odciągnąć Listenera.

**Plan testów:** EditMode dla zasięgu, wielu źródeł, tie-break, wygasania i konfliktów; PlayMode intent→wykonanie.

**Wpływ na save i kompatybilność:** Pamięć hałasu żyje tylko w BoardState.

**Wymagany handoff:** Jednozdaniowa reguła Listenera i macierz przykładów.

**Accepted scope (2026-10-15):** Noise-only Listener definition, board-owned event-time hearing memory, stable newest-emission selection and explicit target expiration. `Investigate` retains the origin, immediate step, noise source and emission ID; invalidation consumes the opportunity as Wait without replanning or an undeclared attack. Shambler and Listener opportunities share stable actor-ID initiative and live occupancy. Explicit authored `Listener` content maps to `enemy.listener`, with magnifier/source-diamond presentation before input and lifecycle-safe replay. Published generation configurations, existing Shambler variants, saved layouts and save format are unchanged. [The rule and example matrix](Testing.md#m48-listener) include real command-based luring and the intentional no-pursuit/no-attack fallback. Final full EditMode **921 passed, 0 failed, 1 expected pre-existing Explicit M4.6 skip** and graphics-enabled PlayMode **123/123** passed. New memory **7/7**, Listener domain **12/12**, turn scenarios **7/7** and presentation **3/3** passed. Independent read-only reviews of core execution, hearing/initiative, composition and presentation all returned **PASS**, after larger provider requests failed to return a verdict. The owner explicitly requested direct Lead implementation without Developer delegation; independent review was retained. No scene/prefab, package/settings or protected agent configuration changes. M4.9 remains a separate moderated human-readability gate, not an automated acceptance claim.

---

## `M4.9` — Bramka czytelności intentów i hałasu

**Status:** `Done` - owner-recorded `Proceed` on 2026-11-12 with a limited-sample exception.
The owner accepts the available feedback from two external testers plus separate owner
participation, judges symbol comprehension sufficient and waives further recruitment and
missing protocol-specific measurements. The owner is not a third independent tester; no
case scores or completed 5-8-person cohort are claimed. See the dated decision in
[M4.9 validation](Validation/M4.9.md).
**Priorytet:** P1  
**Powiązany kontrakt:** bramka intentów z sekcji 22.

**Rationale:** Poprawne testy jednostkowe nie dowodzą, że człowiek rozumie ikonę, zasięg i moment blokowania planu. Content narzędzi nie powinien powstać, dopóki ta informacja jest nieczytelna.

**Obecne zachowanie:** Shambler, Listener i noise UI mogą przejść testy techniczne, ale nie mają wspólnego wyniku playtestu.

**Oczekiwany rezultat:** Moderowany scenariusz mierzy przewidywanie intentów oraz świadome użycie hałasu; wyniki prowadzą do `Proceed`, `Revise` albo `Stop`.

**Zakres:** 5–8 krótkich sesji, scenariusze bez/ze wskazówką, zapis przewidywań przed turą i analiza błędów.

**Non-goals:** Bez nowych mechanik, publicznej analityki, testu marketingowego i poprawiania produkcyjnych plików w tej samej karcie.

**Zależności:** `M4.7` i `M4.8`.

**Dozwolony obszar plików:** `/Docs/Validation/M4.9.md` oraz test-only fixtures; produkcja read-only.

**Kryteria akceptacji:** Większość uczestników przewiduje znanego zombie; błędy są sklasyfikowane UI/reguła/tutorial; porażkę można wyjaśnić bez ukrytego RNG; istnieje decyzja bramki.

**Plan testów:** Scripted playtest, separate first-contact and learned results, and comparison with explicit automated enemy/noise scenarios. Portable replay comparison applies only after M9.7 acceptance.

**Wpływ na save i kompatybilność:** Brak; profile testowe są izolowane.

**Wymagany handoff:** Zanonimizowana tabela wyników, obserwacje i dokładna rekomendacja dalszego działania.

**Preparation (2026-10-15):** [The M4.9 protocol](Validation/M4.9.md) preregistered 5-8 moderated sessions, separate first-contact/learned responses, counterbalanced forms, whole-phase prediction locking, error categories and explicit decision thresholds. A test-only fixture exports two forms of four Shambler cases, four Listener cases and a two-branch deliberate-lure choice using production composition/resolution/presenters, without production changes. Full graphics-enabled PlayMode **125/125** and final focused export **2/2** passed. Independent technical and protocol preparation reviews returned **PASS**, with scoring ambiguities resolved. Eighteen blind images, twenty moderator outcome images and empty response templates are external technical materials, not participant evidence. At preparation, formal participants and locked responses were zero and the human gate was Pending. The owner requested direct Lead implementation without Developer delegation and retained independent review. Preparation alone did not authorize M5 content; the later owner acceptance above supplies the gate decision without rewriting this evidence.

### Bramka M4

M4 is accepted when 10,000 active-configuration seeds produce no invalid boards, explicit generator/enemy/noise scenarios are repeatable, global RNG does not control gameplay, and testers can predict Shambler/Listener behavior and intentionally use noise. Portable replay is not required unless M9.7 has separately been accepted.

---

# M5 — Narzędzia i systemowa interakcja

---

## `M5.1` - Common targeted interaction model

**Status:** `Done` - accepted 2026-10-15 after direct Lead implementation, owner-authorized self-review, full EditMode and graphics-enabled PlayMode validation, and correction of the traversal test fixture. No independent review verdict is claimed.
**Priority:** P1
**Related contract:** sections 9, 10, 13.1 and 18.

**Rationale:** Axe, shovel, pickup and push must not introduce separate target-selection and input paths. A common target model validates the selected action before charging and exposes every legal choice.

**Starting behavior:** `InteractCommand(TargetId)` and the central resolver already provided an adjacent feedback-only interaction. PC target selection and a shared option/availability query were missing; the earlier collider-oriented description was historical.

**Expected outcome:** `InteractionQuery` returns actions on explicit targets, and `InteractCommand` identifies the selected possibility. No legal target means no turn cost. Query and modal preview retain the exact ground-entity identity and never remove or mutate it before an accepted command commits.

**Scope:** Query model, target IDs/positions, availability codes, basic collect/push hooks and a highlight presenter. The option model may represent a future decision-required pickup without implementing the M10 `Use now / Store / Leave` flow.

**Non-goals:** Tools, expanded inventory, radial menus, crafting, automatic selection of a preferred interaction, and changes to ordinary automatic-food collection.

**Dependencies:** M4 gate. The owner requested M5.1 implementation after being informed that M4.9 remains Pending, and requested direct Lead implementation/self-review without Developer or independent Reviewer. This execution exception is recorded only for M5.1; it neither supplies human evidence nor accepts M4 or authorizes subsequent M5 cards.

**Allowed file area:** Core Interaction/Turns/Board, Presentation/Interaction and tests, plus the minimal existing GameManager/presentation/input wiring needed to connect the picker to the production gate. No scenes, prefabs, saves, package changes or project settings are required.

**Acceptance criteria:** Query does not mutate state; the command identifies a stable target; invalid/stale targets are free; cancel/preview leave the same ground instance in `BoardState`; all legal targets are visible without relying only on color.

**Test plan:** EditMode empty/single/multiple/stale target, shared availability checks and accepted/rejected turn phases; PlayMode selection, cancel, animation parity, numbered rendered targets, terminal disposal, and production movement/pause gating.

**Save and compatibility:** No new persisted state. The legacy `InteractCommand(TargetId)` constructor remains compatible; query-built commands also capture action ID and target position. Ordinary automatic food remains movement-owned.

**Implementation:** One board-owned `InteractionQuery` is shared with `TurnResolver`. Immutable options are ordered by target ID and action ID. Confirmation revalidates target identity, position, range, applicability and effect preconditions before effects, the existing action cost, noise and enemy phases. `DecisionRequired` options cannot commit without a future complete decision. The board-owned PC picker opens with E, uses explicit list/arrow selection and confirmation, and cancels for free. White numbered outlines identify all legal options; the selected outline changes shape as well as its label. Its separate input owner survives GameManager gate refreshes, blocks rapid double submission and prevents Escape cancellation from also opening pause. Terminal outcomes cannot reacquire a disposed picker's block.

| Target type | Explicit command/action | Accepted cost |
| --- | --- | --- |
| Interactive entity without a food reward | `InteractCommand(id, position, "interact")` | One turn and the current central action food cost; feedback-only compatibility hook. |
| Explicitly interactive food item | `InteractCommand(id, position, "collect")` | Remove the exact item and restore its reward first, then one turn and the central food cost. Ordinary automatic food is unchanged. |
| Authored obstacle opted into the push hook | `InteractCommand(id, position, "push")` | Move only the target one cardinal cell away, then one turn and the central food cost. Destination must be in bounds with walkable non-exit terrain and no obstacle, actor or item. No production push content is added. |
| Invalid, displaced, unsupported, blocked or decision-required selection | Rejected; preview/cancel submit nothing | No turn, food, tool consumption, noise emission/aging or enemy phase. |

**Multiple-choice example:** An adjacent opted-in crate can expose both `interact` and `push`, while another adjacent entity exposes its own option. Every available option is numbered and listed; no action is selected automatically, and confirmation executes only the selected target/action pair.

**Traversal fixture correction:** The earlier full PlayMode run exposed a variable-input lifecycle test: a GUID-based run ID changes addressed board seeds, while its shortest-path bot treats current enemy cells as permanent walls and ignores attack risk. A bounded diagnostic reproduced both blocked-bot paths and a fatal action despite abundant food; temporary probes were removed. At the owner's request, the lifecycle scenario now starts from a fixed persisted run identity and uses combat-free 3x3 segment fixtures through the existing runtime composition/publication boundary. The actual production command path, scene reloads, route choices, save boundaries, discovery, and Continue remain exercised. Assertions retain the same address after Continue, require two completed days, unchanged HP, exactly four charged moves per segment, and matching persisted resources. A missing or unexpectedly finalized run now produces an explicit assertion rather than a null dereference. This test-only correction does not change generation, combat, or save rules, and does not replace their separate scenario coverage.

**Acceptance (2026-10-15):** Unity 6000.3.21f1 compiled the final state. Full EditMode passed 934 tests with only the existing Explicit M4.6 10,000-seed milestone skipped. Full graphics-enabled PlayMode passed 134/134 with no skipped tests, including the repaired traversal scenario, explicit missing-run regression, numbered-marker pixel checks, animation parity, terminal picker disposal, and production movement/pause gating. The focused traversal regressions passed 2/2 before the full run. Lead self-review retained the original route/discovery/save assertions and found no remaining M5.1 blocker. Developer and independent Reviewer delegation were explicitly waived by the owner for this card only. M4.9 remains Pending; no human-playtest result, independent review verdict, commit, or push is claimed.

---

## `M5.2` — Dwa sloty i stan instancji narzędzia

**Status:** `Done` (2026-10-16)
**Priorytet:** P1  
**Powiązany kontrakt:** sekcja 13.1.

**Rationale:** Dwa generic equipment slots tworzą czytelny koszt okazji. They remain separate from the future spatial backpack rather than acting as a substitute for or becoming cells inside it. Definition, run instance, and authored atlas source need different identities.

**Current behavior:** `RunState` owns exactly two generic equipment cells backed by immutable tool-instance snapshots. Shared definitions, instance identity, charge invariants, explicit equip/replace/remove, compatible persistence, and read-only HUD are implemented. Tool pickup, turn-based use, and effects remain outside this card.

**Oczekiwany rezultat:** `ToolDefinition` ma stabilne ID i niezmienne dane, `ToolInstanceState` has a run-local instance ID, definition ID, and charges, while `RunState` owns exactly two generic slots. A future `toolSourceId` identifies where an instance came from and is never used as the instance ID.

**Zakres:** Model, equip/replace/remove, inwarianty charges, konfiguracje placeholder axe/shovel i podstawowy read-only HUD.

**Non-goals:** Bez użycia narzędzia, spatial bag/pockets, craftingu, stacków, napraw, ulepszeń, losowych affixów i trwałego przenoszenia narzędzi między runami.

**Zależności:** `M5.1` i `M1.2`.

**Dozwolony obszar plików:** Core Tools/State, GameData/Tools, Presentation/HUD, tests.

**Kryteria akceptacji:** Są dokładnie dwa sloty; definitions nie są mutowane; dwa runy nie współdzielą charges; UI obserwuje stan; nie można utworzyć ujemnych charges.

**Plan testów:** EditMode equip/replace/empty/charges/copy; PlayMode HUD po reload sceny.

**Save and compatibility impact:** The current run writer uses schema v4 with two nullable equipment cells, stable definition/instance IDs, charges, and the durable instance allocator. Readers retain v1-v3 support: empty legacy cells stay empty; occupied legacy cells retain their definition and charges and receive deterministic `tool.N` instance IDs in slot order. Migration does not reset the run, refill tools, rewrite a file on read, change layout RNG/travel identity, or alter profile schema v2. Backup recovery preserves equipment and allocator gaps.

**Definition and instance contract:** `ToolDefinition` is shared immutable content; remaining charges live only in immutable `ToolInstanceState` snapshots. The run allocates monotonically numbered run-local `tool.N` IDs, rejects duplicate equipment, and preserves the allocator after removal or replacement. `EquipTool` requires an empty cell; explicit `ReplaceTool` and `RemoveTool` return the displaced instance. Zero charges remain an occupied slot. A new run clears both slots and its allocator without touching profile knowledge. The future authored `toolSourceId` is not an instance ID and is not introduced by this card.

**Content and presentation:** Authored `axe.basic` and `shovel.basic` placeholders each start with three charges; these are provisional content values, not implemented tool effects or final balance. Both cells accept either definition. The read-only HUD observes the active run, refreshes after changes, recreates after scene reload/Continue, and is hidden during Day/setup and terminal/route-choice presentation. Its reserved top band does not cover the inspectable board. No tool is automatically granted and no tool-use command, pickup decision, backpack, or pocket is added.

**Unknown definition policy:** A syntactically valid unknown definition ID retains its slot, instance ID and exact nonnegative charges through load/save/recovery; it is neither dropped, substituted, nor refilled. The HUD displays `Unknown tool` and its remaining charges. Content lookup owns future availability; malformed equipment is rejected through the existing controlled persistence failure path.

**Acceptance (2026-10-16):** Started from clean baseline `8e655acb78eef4aa0cbb581ff599156baa561f17` on `M5/2/ItemsItems` in Git root `D:/Repos/HallowBlaze`. Unity 6000.3.21f1 compiled the final implementation. Full EditMode passed 951 tests with only the existing Explicit M4.6 10,000-seed milestone skipped; full graphics-enabled PlayMode passed 138/138 without skips. Coverage includes immutable ownership, equip/replace/remove, invalid/depleted charges, atomic restore, allocator gaps/overflow, v1-v4 migration, unknown IDs, isolated file round-trip/backup recovery/profile preservation, real scene reload/Continue, HUD lifetime, and nonblank label pixels at 1280x720 and 320x640. Lead self-review, editor diagnostics, metadata-pair and diff checks found no remaining M5.2 blocker. The owner explicitly requested solo work and continuation of M5.2 despite the still-Pending M4.9 human gate; no independent review or human-playtest verdict is claimed. No commit or push was performed, and this exception does not authorize M5.3.

---

## `M5.3` — `UseToolCommand` i atomowe zużycie charges

**Status:** `Done` (2026-10-16)
**Priorytet:** P1  
**Powiązany kontrakt:** sekcje 9, 10 i 13.1.

**Rationale:** Narzędzie nie może zużyć ładunku lub tury, jeśli cel stał się nieważny. Walidacja, efekt, hałas, koszt i charge muszą być jednym wynikiem resolvera.

**Current behavior:** The central resolver supports explicit tool decisions with shared preview/commit validation. Accepted use applies the direct effect, one charge, the current action-cost policy, and configured noise in one result. Rejected or stale decisions leave gameplay state and later phases unchanged. Placeholder tools still have no concrete effects.

**Oczekiwany rezultat:** `UseToolCommand(slot, target)` jest najpierw w pełni walidowane, a accepted result atomowo emituje efekt, noise, charge spend i bieżący policy-driven koszt tury; it does not own a permanent assumption that every future action costs exactly one `Food`.

**Zakres:** Command/result, dispatch do zachowania tool definition, kody błędu, eventy i podgląd konsekwencji dostępnych przed potwierdzeniem.

**Non-goals:** Bez konkretnych efektów axe/shovel, rollbacku po animacji, durability repair i dowolnych skryptów narzędzi z dostępem do Unity.

**Zależności:** `M5.2` i `M4.7`.

**Dozwolony obszar plików:** Core Tools/Turns/Interaction, presentation preview, tests.

**Kryteria akceptacji:** Invalid target/empty slot/zero charges nie zmieniają stanu; accepted use zużywa dokładnie jeden charge i jedną turę; noise jest częścią tego samego result; podwójny submit jest blokowany.

**Plan testów:** EditMode pełna macierz walidacji i atomicity; PlayMode preview/confirm/cancel/rapid input.

**Save and compatibility impact:** Accepted charges are stored in `RunState` and serialized at the existing run-save boundaries. Run schema v4 and profile schema v2 are unchanged; no migration or reset is added. The isolated file-save regression confirms the exact instance ID and remaining charges after command execution and reload. Preview selections and commands are not persisted.

**Selection and dispatch:** `UseToolCommand` captures the generic slot, run-local instance ID, expected charges, exact target ID/position, and selected action ID. `ToolUseQuery` validates that snapshot and dispatches by definition/action ID through trusted deterministic domain effects. Empty/depleted/invalid slots, replaced instances, changed charges, missing/displaced/distant targets, unsupported behavior, and blocked or decision-required effects reject without fallback. Captured charges invalidate replay of an accepted decision. The same catalog and immutable `ActionCostPolicy` are shared by the runtime, picker and resolver through both composers. The default policy remains one Food for ordinary board commands; tests exercise a different policy without introducing future M10 cost tiers.

**Preview and presentation:** The existing numbered interaction picker also lists explicit tool options with generic slot, direct-effect label, target position, one turn, one charge, current Food cost and noise strength/lifetime. Opening, selection and cancellation remain free. Independent input owners, same-frame hold, rapid-confirm protection, animation parity, terminal disposal and recovery are preserved. New tool events have read-only presentation handlers. Canceling replay after resolution does not refund charges or rerun the command.

**Ordered result:** A nonterminal accepted tool use emits `ToolUsed`, the behavior's direct-effect events, `ToolChargeSpent`, `ActionCostApplied`, and `Noise` when configured strength is positive. `PlayerStarved` follows these events when the accepted cost exhausts Food; that terminal result skips hostile/environment/planning phases. Otherwise the existing controller runs each later phase once and ages only pre-command noise. The controlled test effect produces `ToolUsed -> EntityMoved -> ToolChargeSpent -> ActionCostApplied -> Noise`; the starvation case appends `PlayerStarved`. A rejected decision returns an empty event list, no consumed turn, no resource/charge change, no emission/aging and no later phases.

**Scope boundary:** No production behavior is registered for `axe.basic` or `shovel.basic`; their effects remain M5.4/M5.5. Test-only registered effects exercise the complete resolver/picker path without changing production content. No pickup, bag, pocket, repair, scene, prefab, package or project-settings changes are included.

**Acceptance (2026-10-16):** Started from clean baseline `7de0b2b722b23cc3bc8046773ff20d678c6b78f2` on `M5/2/ItemsItems` in Git root `D:/Repos/HallowBlaze`. The owner explicitly requested direct implementation without Developer delegation and allowed Reviewer use; the card-specific M4.9 exception does not close the human gate or authorize M5.4. Unity 6000.3.21f1 compiled the final implementation. Full EditMode passed 987 tests with only the existing Explicit M4.6 10,000-seed milestone skipped; full graphics-enabled PlayMode passed 143/143 without skips. Final focused domain/persistence tests passed 69/69 and ordered-presentation tests 28/28. Independent Reviewer returned PASS for the domain, picker/input lifetime, and runtime/event-handler integration in bounded read-only reviews; one unanswered integration invocation was replaced by the two smaller completed reviews. Baseline/scope, generated metadata, editor diagnostics and whitespace checks passed. No commit or push was performed.

---

## `M5.4` — Siekiera: szybsza trasa za duży hałas

**Status:** `Done` (2026-10-16)
**Priorytet:** P1  
**Powiązany kontrakt:** sekcje 12, 13.2 i 13.4.

**Rationale:** Samo „szybciej usuwa krzak” jest płaską premią. Duży hałas zamienia oszczędność czasu w przestrzenne ryzyko i łączy siekierę z Listenerem.

**Current behavior:** Opted-in soft obstacles have board-owned clearing progress and two explicit actions: tool-free manual work and a faster, louder axe cut. Production content opts in only `legacy.wall`; boundary decoration, unrelated trees, stone and actors are not axe targets. Legacy `Wall.hp` no longer decides this path's progress or removal.

**Oczekiwany rezultat:** Krzew/miękka drewniana przeszkoda ma wolną alternatywę bez narzędzia; axe usuwa ją szybciej, zużywa charge i emituje czytelny głośny noise.

**Zakres:** Domenowy stan przeszkody/progress, akcja ręczna, efekt axe, konfiguracja liczb, events, audio/visual feedback i fakt `AXE_CREATES_LOUD_NOISE`. Axe board instances use stable tool definitions and may expose a distinct authored source ID for M8.5.

**Non-goals:** Bez walki siekierą, ścinania każdego drzewa, craftingu, trwałych ulepszeń i drugiego zastosowania „barykada”, dopóki pierwsze nie przejdzie bramki.

**Zależności:** `M5.3` i `M4.8`.

**Dozwolony obszar plików:** Core Tools/Obstacles/Knowledge, configs, presentation/prefabs jawnie wymienione, tests.

**Kryteria akceptacji:** Obie trasy są legalne; axe zawsze jest szybsza według config; noise i charge są pokazane przed/po akcji; brak axe nie softlockuje; Listener reaguje na dokładnie ten noise event.

**Plan testów:** EditMode explicit cost/charge/noise command sequences; PlayMode obstacle interaction with/without an axe and Listener response. Portable replay is additional coverage only after M9.7 acceptance.

**Save and compatibility impact:** Run schema v4 already stores the changed axe charges at existing run-save boundaries. Profile schema v2 already accepts stable fact IDs and now retains `AXE_CREATES_LOUD_NOISE` without a schema bump or reset. The fact is checkpointed only after presenting its actual axe-noise event; preview, rejection, equipment ownership and manual work do not discover it. Knowledge never enables the action. Clearing progress belongs to `BoardState`, is independently cloned, and is removed with its obstacle; a reconstructed board starts fresh under the existing no-mid-board-save contract. New runs clear equipment, not profile knowledge. Published layout/RNG identities and generation budgets remain unchanged.

**Configured trade-off:** `Assets/GameData/Tools/Resources/AxeClearing.json` is the shared source for both alternatives. It requires at least two manual actions for a fresh supported obstacle and a strictly louder axe emission. Current prototype values are:

| Alternative on a fresh obstacle | Accepted turns | Food under the current policy | Charges | Noise per action | New noise lifetime |
| --- | --- | --- | --- | --- | --- |
| Clear by hand | 3 | 3 | 0 | Strength 1 | 2 subsequent accepted commands |
| `axe.basic` / `chop` | 1 | 1 | 1 | Strength 6 | 2 subsequent accepted commands |

Manual work persists between actions and the axe completes whatever work remains. If only one manual action remains, the axe no longer saves another turn; the manual preview states that remaining count rather than implying a nonexistent advantage. Each accepted action uses the shared cost policy and one normal hostile opportunity, unless it ends the board. A single blocked corridor can still be cleared and exited with empty tool slots.

**Events and observation:** Manual clearing emits `InteractionPerformed -> ObstacleWorked -> ActionCostApplied -> Noise` when configured strength is positive. Axe use emits `ToolUsed -> ObstacleWorked -> ToolChargeSpent -> ActionCostApplied -> Noise`. Completion removes authoritative obstacle occupancy before noise propagation, so the new footprint can pass through the cleared cell. The Listener remembers the exact `BoardNoise` carried by that event and shown by presentation, executes its previously announced intent first, then plans its next investigation. Rejected empty/depleted/stale/displaced/unsupported selections do not change work, charges, food, noise age, facts or enemy opportunities.

**Presentation and evidence:** The numbered picker shows manual remaining work and both alternatives' turn/Food/charge/noise consequences before confirmation. Non-color work fractions, the authored damaged sprite/chop clip, hidden cleared views, current equipment charges and the existing strength/lifetime footprint show the result without relying on animation or audio. PlayMode captures with real project sprite assets and the HUD are generated outside the repository as `%TEMP%/HB-M54-manual.png` and `%TEMP%/HB-M54-axe.png`; assertions verify nonblank glyph pixels and exact displayed/heard footprint cells. The actual audio adapter is tested without changing legacy HP. Recovery reads progress without replaying audio; terminal/disposal paths release the owned labels.

**Acceptance (2026-10-16):** Started from clean baseline `1bce2b7625950af57ff914953e72d84c95d23f80` on `M5/4/Axe` in Git root `D:/Repos/HallowBlaze`. The owner's explicit M5.4 continuation authorizes this card despite the still-Pending M4.9 human gate; no human result or automatic M5.5 authorization is claimed. Direct Lead implementation used no Developer delegation. Unity 6000.3.21f1 compiled the final implementation. Full EditMode passed 1001 tests with only the existing Explicit M4.6 10,000-seed milestone skipped; full graphics-enabled PlayMode passed 152/152 without skips. Final focused domain/board/noise checks passed 30/30, production axe presentation/audio/save/capture scenarios passed 8/8, and neighboring content/presentation checks passed 33/33. Independent Reviewer returned PASS for domain/Listener behavior, presentation/audio/lifecycle, and content/runtime/knowledge persistence. Baseline, generated metadata, editor diagnostics, scope and whitespace checks passed. No scene, prefab, settings, package or generator files were modified; no commit or push was performed. Pickup/replacement remains M5.6, shovel behavior M5.5, and barricades remain outside this card.

---

## `M5.5` — Łopata: schowek i dół

**Status:** `Done` (2026-10-16).
**Priorytet:** P1  
**Powiązany kontrakt:** sekcje 13.3 i 13.4.

**Rationale:** Łopata ma łączyć eksplorację z manipulowaniem planszą, a nie wyłącznie skracać animację zbierania. Schowek daje korzyść ekonomiczną, dół daje taktyczną kontrolę pola.

**Implemented behavior:** Explicit `legacy.buried-food` caches share board-owned progress: three manual actions or one shovel action reveal one `shovel.cache-ration` item. The item retains its source entity ID and stable board-local `cache.reward.<entity-id>` instance ID; the pre-M10 adapter collects that exact item before charge/action cost. An uncollected reward remains board state. Only explicitly authored `shovel.diggable` terrain supports pits; ordinary floors are not inferred as diggable.

**Oczekiwany rezultat:** A marked cache has a slow alternative or explicitly optional reward; the shovel reveals it quickly. The reward is represented by one concrete stable item definition/instance rather than a raw `RestoreFood` call. Before M10, a compatibility adapter may resolve that item immediately under O-003; M10.5 replaces the adapter with the shared item decision. The second shovel use creates a temporary pit for a supported archetype.

**Zakres:** Dig targets/progress, cache reward through a concrete item instance and stable definition ID, transitional pre-M10 reward adapter, pit state/lifetime, interakcja Shamblera, charges, events i fact `PIT_TRAPS_SHAMBLER`. Shovel board instances may expose a distinct authored source ID for M8.5.

**Non-goals:** Bez dowolnego kopania każdego pola, terraformingu, losowej ukrytej pułapki, obrażeń jako walki i obowiązkowego celu wymagającego losowego łopaty.

**Zależności:** `M5.3`, `M3.7` i `M4.3`.

**Dozwolony obszar plików:** Core Tools/Terrain/Enemies/Knowledge, configs, presentation, tests.

**Kryteria akceptacji:** Invalid terrain is free; the pit has explicit lifetime/effect; exit remains reachable without the shovel; the cache creates exactly one identifiable reward item and the transitional adapter resolves its reward before the cost under the active contract; facts unlock only after observation; no code path bypasses the item identity with a direct resource mutation.

**Plan testów:** EditMode cache/pit/lifetime/enemy/softlock validation; PlayMode oba zastosowania i UI pozostałych tur/charges.

**Wpływ na save i kompatybilność:** Charges/facts as in M5.4; pit and an uncollected revealed cache item are `BoardState`. M10.5 later owns the item transfer choice without changing the cache/source identity.

**Wymagany handoff:** Macierz zastosowanie → korzyść → koszt/ryzyko → alternatywa bez narzędzia.

**Application matrix:**

| Application | Benefit | Cost / risk | Tool-free alternative |
| --- | --- | --- | --- |
| Marked cache | One concrete Food +10 item in one action instead of three | One turn, Food -1, one charge; noise strength 2 / lifetime 2 | Three manual actions, Food -1 and the same noise per action; optional reward may also be left unexplored |
| Pit on explicitly authored ground | A Shambler actually entering the cell waits until pit expiry, without damage | One turn, Food -1, one charge; noise 2 / 2; visible pit survives four subsequent accepted commands | Keep using the walkable route or avoid the enemy; no mandatory objective or exit requires a pit |

**Lifetime and observation:** Fresh pits retain all four turns on the creation command. Only pre-command pits age after acceptance, before locked enemy execution; rejection ages nothing. Expiry clears the hold, but a published Wait still executes before normal planning resumes. Player and Listener movement is unaffected. Presentation shows `CACHE n/3`, `PIT Tn` and `WAIT`, plus existing charge/cost/noise previews. Only replaying an actual `ShamblerTrappedEvent` observes and durably records `PIT_TRAPS_SHAMBLER`; creation, preview, cancellation and unpresented domain resolution do not. Facts never enable these rules.

**Scope and compatibility:** Run schema v4 / profile schema v2 remain unchanged. Charges and observed facts use existing save boundaries; pits, cache progress, reward tombstones and uncollected items are transient `BoardState` with independent clone collections. No automatic equipment, pickup/replacement, atlas source IDs, scenes, prefabs, generator placement/version changes, settings or packages were added. Explicit authored ground is opt-in; published generators remain unchanged.

**Acceptance:** Completed from clean `9505c75447a3d9c8a17f198de959699b95a6b6ed` on `M5/5/Shovel`, Git root `D:/Repos/HallowBlaze`, by direct Lead implementation at the owner's request without Developer delegation. Unity 6000.3.21f1 passed full EditMode 1030 tests with only the existing Explicit milestone skipped, full graphics PlayMode 157/157, final focused domain/composition 59/59 and shovel presentation 5/5. Independent Reviewer returned PASS for cache/reward, pit/enemy and presentation/integration; a bounded recheck resolved unsupported dead-code claims and confirmed resolver ordering. Asset/meta, scope, diagnostics and whitespace checks passed. The owner's card-specific authorization does not close M4.9 or authorize M5.6. No commit or push was performed.

---

## `M5.6` — Conscious tool pickup and slot replacement

**Status:** `Done` (2026-10-16); O-003 remains resolved as of 2026-09-27.
**Priorytet:** P1  
**Powiązany kontrakt:** sekcje 13.1, 18 i O-003.

**Rationale:** Przy dwóch pełnych slotach znalezione narzędzie tworzy ważny wybór, ale przypadkowa zamiana byłaby karą za wejście na pole. O-003 now fixes the pre-M10 split: food remains automatic and transitional, while a tool requires conscious pickup and routing to the separate equipment bar.

**Implemented behavior:** A board-owned `GroundToolState` separates the entity, run-allocated instance, content definition, remaining charges and optional authored source. The existing target picker offers conscious equipment pickup. The first free generic slot is selected automatically only after confirmation. Full equipment opens a comparison of both slots with `Replace` and `Leave`; a complete `PickupToolCommand` retains the exact ground snapshot, position and selected slot identity/definition/charges. Revalidation rejects invalid, stale or replayed choices before mutation.

**Oczekiwany rezultat:** A consciously accepted tool pickup automatically fills a free generic tool slot. With both slots occupied it presents `Replace` or `Leave`; cancel/leave is free, the ground instance remains, and no equipped tool is silently destroyed. Transitional automatic food remains unchanged until M10.

**Zakres:** Tool pickup command, stable board entity/tool instance and optional source IDs, modal slot choice, UI comparison of definition/charges, equipment presentation, and turn integration.

**Non-goals:** No generic consumable prompt, bag, side pockets, spatial placement, carried-item discard, stacks, trade, crafting, or automatic destruction of an equipped tool. Those consumable semantics belong to M10.

**Zależności:** `M5.2`, `M5.3`, `M5.1`, and accepted O-003 in the contract.

**Dozwolony obszar plików:** Core Items/Tools/Turns, Presentation/Equipment/Interaction, configs/prefabs i tests.

**Kryteria akceptacji:** Conscious pickup into an empty slot and confirmed replacement each mutate exactly one slot and resolve the accepted turn once; `Leave`, cancel, invalid/stale replacement, and full-slot refusal cost nothing and keep the same ground instance; rapid input cannot duplicate a tool; UI shows both definitions and charges.

**Plan testów:** EditMode empty/full/replace/leave/cancel/stale/source-instance identity; PlayMode modal/input/reload; regression proving accepted O-003 automatic food is unchanged before M10.

**Wpływ na save i kompatybilność:** Run DTO zachowuje wynik zamiany; brak nowych danych profilu.

**Wymagany handoff:** Reference resolved O-003, provide the full tool modal flow, and list the seams intentionally reserved for M10 without implementing them.

**Accepted replacement outcome:** The owner requested autonomous decisions when asked about the displaced tool. M5.6 uses a lossless exchange, recorded in contract section 13.1: the incoming instance occupies exactly one chosen slot and the old tool remains at the original ground entity/cell with its existing ID and charges. It does not inherit the incoming source ID. This is an equipment exchange, not an implementation of carried-item discard or a generic drop command.

**Modal flow:**

1. `E` opens the free shared picker with the ground tool's definition, charges and current action consequences. Movement onto the tile never collects it.
2. Confirming a pickup with free capacity transfers the same instance into the first free slot as one accepted command.
3. With full equipment, the first confirmation only opens the free comparison. The player explicitly selects one of the two slot snapshots, then confirms `Replace`; choosing a slot alone resolves nothing.
4. Accepted pickup/exchange costs one normal action and Food -1 under the current policy, spends/refills no charge and emits the existing interaction noise, strength 4 / lifetime 2. It does not allocate a new tool ID. The normal controller runs later phases once unless the action is terminal.
5. `Leave`, Escape, cancellation, incomplete full-slot refusal and invalid/stale decisions are free. The same ground instance remains. The modal and remainder-of-frame input ownership prevent accidental movement, repeated submission and duplication; independent pause/modal blocks survive closure.

**Integration and compatibility:** Both runtime composers accept explicit existing tool-instance bindings without allocating or equipping them. Blueprint bindings additionally validate entity/definition and authored source parity; invalid, unallocated, already-equipped or duplicate bindings cannot publish a partial runtime. Existing versioned generators, placements, prefabs and scenes are unchanged. Ground labels and the equipment HUD read current definitions/charges, including the old tool after exchange. Run schema v4 preserves resulting equipment identities, charges and allocator; profile schema v2 is unchanged. Ground tools remain transient board state at existing reconstruction/save boundaries. O-003 automatic food still resolves before movement cost. No tool-source knowledge or mechanical fact is inferred from pickup.

**Reserved seams:** M10 owns the shared consumable `Use now` / `Store` / `Leave` decision, bag/pockets, placement and carried-item discard, including migration of the shovel-cache reward adapter. This card adds none of those behaviors and does not change transitional automatic food. M8.5 remains responsible for fixed-source discovery and atlas knowledge.

**Acceptance:** Completed from clean `9e1a6f0df5726b4d0eee81dd525afad18a2d10fa` on `M5/6/ToolPickUp`, Git root `D:/Repos/HallowBlaze`, by direct Lead implementation without Developer delegation. After the review correction preserving authored entity traits, Unity 6000.3.21f1 passed full EditMode 1061 tests with only the existing Explicit milestone skipped and full graphics PlayMode 163/163. Focused transfer/composition passed 54/54; the correction/state gate passed 33/33; pickup PlayMode passed 6/6, including actual scene unload, isolated save/reload, modal/input scenarios and desktop/portrait pixel checks. Independent Reviewer returned PASS for domain, picker/modal, composers and replay/lifetime after bounded sequential retries for provider failures. Scope, metadata, diagnostics and whitespace checks passed. M4.9 remains Pending without human results; this card-specific owner authorization does not authorize M5.7. No commit or push was performed.

---

## `M5.7` — Field Notes dla faktów systemowych

**Status:** `Done` (2026-10-16)

**Priorytet:** P1  
**Powiązany kontrakt:** sekcje 4, 5.4, 13.4 i 18.

**Rationale:** Druga forma progresu to zrozumienie reguł. Dziennik ma utrwalać zaobserwowany fakt i wspierać pamięć, ale nie zdradzać skutku przed eksperymentem.

**Obecne zachowanie:** `ProfileState` potrafi przechować IDs faktów, lecz gracz nie ma uporządkowanego widoku ani momentu odkrycia.

**Oczekiwany rezultat:** Po pierwszej obserwacji fakt trafia do profilu, pojawia się jednoznaczny feedback i jest dostępny w Field Notes z tekstem/ikoną; nieodkryte fakty nie zdradzają treści. Mechanical `FactDiscovery` is a separate event/model from M8.5 `ToolSourceSighted` location knowledge.

**Zakres:** `FactDefinition`, event discovery, lokalizacja robocza, ekran/lista notesów i pierwsze fakty axe/shovel/Listener.

**Non-goals:** Bez pełnego bestiariusza, checklisty procentowej, quizów, automatycznego tutorialu i bonusów statystyk.

**Zależności:** `M5.4`–`M5.6` i `M2.3`.

**Dozwolony obszar plików:** Core Knowledge/Profile, GameData/Facts, Presentation/FieldNotes, persistence, tests.

**Kryteria akceptacji:** Fact odkrywa się tylko po zdefiniowanej obserwacji, dokładnie raz; trwa przez nowy run; unknown nie pokazuje treści; UI nie jest jedynym właścicielem danych.

**Plan testów:** EditMode trigger/idempotency/save migration; PlayMode feedback i ponowne otwarcie po death/new run.

**Wpływ na save i kompatybilność:** Profil zapisuje stable fact IDs; brakująca definicja ma kontrolowany placeholder, nie niszczy profilu.

**Wymagany handoff:** Rejestr facts: ID, warunek odkrycia, tekst, system źródłowy.

### Implementation Outcome - 2026-10-16

The owner explicitly authorized M5.7 from clean baseline `ceadef295a903f781f8fe718e7e2ae9669ab01cd`
on `M5/7/FieldNotes`. Direct Lead implementation added immutable fact definitions, typed presented
observations, idempotent `FactDiscovery`, a durable checkpoint/retry boundary and a profile-owned
Field Notes reader. The [authored registry](Testing.md#m57-field-notes) records the exact ID,
condition, working English title/text, icon and mechanical source system for axe noise, a trapped
Shambler and an executed Listener investigation. Unknown rules never create rows or hints; missing
definitions retain their saved IDs with a neutral placeholder. Notes and feedback persist through
death/new runs, while explicit New Game replaces the profile. Reading is free and uses an
independent input owner; resize remains live while the post-death GameManager is disabled.

Unity 6000.3.21f1 passed full EditMode 1069 tests with only the existing Explicit generation
milestone skipped and final graphics PlayMode 169/169. Focused state/persistence passed 106/106,
presentation gate 32/32 and Field Notes 6/6, including production event replay, unpresented-output
rejection, animation parity, checkpoint compatibility, death/new-run/New-Game and nonblank
1280x720 / 320x480 renders. Independent Reviewer returned PASS for domain/persistence, observation
triggers, UI/lifecycle and the final post-death resize delta. Scope, diagnostics, metadata/GUID,
registry documentation and whitespace checks passed. Profile schema v2/run schema v4, published
generators, scenes, prefabs, settings and packages are unchanged. M4.9 remains Pending without
human results; this card does not close a human gate or authorize M6.1. No commit or push was made.

### Bramka M5

M5 jest zaliczony, gdy oba narzędzia tworzą różne decyzje, każde ma koszt lub ryzyko, brak narzędzia nie tworzy losowego softlocka, a odkryte fakty przeżywają śmierć bez zdradzania niepoznanych mechanik.

### Stone-lure extension - owner planning approval 2026-11-02

The owner approved planning a small stone-throwing distraction prototype. M5.8-M5.11 extend
systemic interaction without reopening M5.1-M5.7 or changing the original M5 gate. Execute this
extension after the expanded M7 gate (including M7.17) and a Proceed verdict from M4.9,
before continuing M8. The 2026-11-03 repair follow-ups take precedence over this prototype.
Approval to write these cards does not start implementation or waive any outstanding human gate.
M6.6 retains its existing landmark gate. Production distribution is not authorized by this
prototype; M5.11 must provide an owner verdict before a separately scoped rollout is planned.
The lowest-priority scent/wind idea remains isolated in M9.8. The original M10-last ordering
is superseded for this extension by the owner's 2026-11-30 execution amendment below.

**Owner execution amendment (2026-11-30):** Execute M5.8-M5.11 in order, with a separate
commit/push and dependent branch for each card. The owner's accepted stone representation
supersedes this extension's original no-backpack assumption: stones use the existing backpack
and side pockets, with stone-only piles of up to five units per `1x1` main-grid footprint,
normal explicit ground pickup, quick pocket throwing and paid backpack use. M5.8 must reconcile
these rules with the already implemented M10 inventory before M5.9 starts. The owner selected
one personal playtest as explicitly limited M5.11 evidence; no result or final verdict exists yet.
This amendment does not enable production drops, general stacking or another milestone.

---

## `M5.8` - Stone-lure rules and prototype contract

**Status:** `Done` (2026-11-30) - owner accepted the complete section 12.1 rule table and limited playtest protocol; documentation checks and independent read-only review passed. No runtime or human-playtest result is claimed.
**Priority:** P1 after M7 repairs and the noise gate.
**Related contract:** sections 9, 10, 11.3.2, 12 and 13; the stone-specific contract is the output of this card.

**Rationale:** A remote noise source gives the player deliberate control over Listener positioning. Fixing the small rule set first prevents a simple lure from growing into combat, a physics simulation or an inventory redesign.

**Current behavior:** Noise and Listener investigation are implemented. The Listener remembers the latest audible emission cell and executes its previously announced intent before a new signal can affect its next plan. No stone-specific supply, throw command or empty-cell targeting flow is specified.

**Expected outcome:** An owner-accepted prototype contract and a concrete scenario table make M5.9-M5.11 executable without inventing player-facing rules in code.

**Scope:** The owner accepted section 12.1: Manhattan range 3; empty walkable non-player landing; throw over intermediate obstacles; one impact noise of strength 4/lifetime 2; no damage/stun/origin sound. Stone piles hold 1..5 units in one 1x1 bag cell or one pocket. Quick throws precede one ordinary primary; bag throws count toward the existing two-use budget, including twice from one pile. Explicit ground pickup supports targeted Use now and partial Store into a selected pile. Bag splitting/merging preserves quantities and creates stable identities only on commit. Discard destroys a pile. Version quantities and split identity state, migrating older items to one without grants. The isolated puzzle starts with three stones, adds explicit collectible piles, and has no recovery/refill/production distribution. One owner playtest supplies explicitly limited evidence and a real verdict; no generic interaction noise may silently replace the lure.

**Non-goals:** Runtime implementation, ballistics, hit chance, bouncing, combat, a third equipment slot, stacking non-stone items, an inventory redesign, random production drops, scent or wind. A reusable landing stone or an automatic refill is not implied.

**Dependencies:** The expanded M7 gate, including `M7.17`, a Proceed verdict from `M4.9`, and the accepted `M4.7`, `M4.8`, `M5.1` and `M5.3` contracts. Existing card-specific human-gate exceptions do not carry over.

**Allowed file area:** `Docs/GameDesignContract.md` for the stone rules and `Docs/TechnicalRoadmap.md` for these four cards, exact follow-up write scopes and acceptance cases. No runtime or asset changes.

**Acceptance criteria:** The owner accepts all listed rule choices, including supply/reset and targeting through obstacles. Examples distinguish the already locked enemy action from the next investigation, an audible versus inaudible impact, a later audible footstep superseding the lure, and unchanged Shambler pursuit. Every follow-up has a closed repo-relative source/test scope before Ready. No unresolved product choice is delegated to an implementation default.

**Test plan:** Documentation consistency and a reviewed command/landing/hearing/stock/cost/locked-action/next-plan table. Check compatibility with existing noise lifetime, hearing-at-emission, initiative, action-cost and save-boundary rules; no Unity run is needed for this documentation card.

**Save and compatibility impact:** Run-owned item quantities and fresh split identities require a new versioned run document in M5.9. Older items migrate to quantity 1, no stones are granted, and profile schema/knowledge remain unchanged. Ordinary travel retains quantities; Continue restores the existing stable checkpoint without a refill. Terminal/new-run reset removes the previous inventory only. No mid-board save or profile erasure is allowed.

**Required evidence:** Owner-approved rule table, example sequences, supply/reset decision and refined M5.9-M5.11 scopes. This acceptance specifies a prototype, not production distribution.

---

## `M5.9` - Atomic stone throw, finite supply and Listener scenarios

**Status:** `Done` (2026-11-30) - atomic stone piles/throws and versioned quantity persistence implemented; focused final EditMode 448/448, runtime PlayMode 22/22 and independent re-review passed. The split-allocation finding is resolved; M5.10 UI and M5.11 human evidence are not claimed.
**Priority:** P1 after M5.8.
**Related contract:** The stone rules accepted in M5.8 and sections 9, 10, 11.3.2 and 12.

**Rationale:** A lure must use the existing resolver, noise footprint and enemy timing rather than a second attraction or resource-consumption system.

**Current behavior:** The command pipeline provides atomic costs, tool effects and noise; Listener memory already supports remote emission cells. Stone rules and supply are pending M5.8.

**Expected outcome:** Existing quick/bag/ground command envelopes atomically consume the approved stone quantities, apply their single accepted action cost and emit the approved landing noise. Existing Listener planning reacts without changing its AI rule.

**Scope:** Implement the accepted command/selection snapshot, finite supply owner/configuration, shared pure availability query, commit-time revalidation, ordered result events and explicit turn scenarios. Use existing runtime composition boundaries to enable controlled fixtures, not production drops. The impact position is authoritative grid data, not a collision or Transform result. Do not let a default player-cell interaction emission supersede the lure. Any separately approved origin noise has an explicit deterministic order in the same result.

**Non-goals:** New enemy perception, Shambler attraction, execution-time replanning, projectile physics, damage, general inventory, production generation/content distribution, new save checkpoints, or portable replay unless M9.7 has independently been accepted.

**Dependencies:** `M5.8`; reuse `M4.7`, `M4.8`, `M5.1` and `M5.3` rather than changing their accepted behavior.

**Allowed file area:** Closed project-relative scope below; new `.cs` files also allow only their Unity-generated `.meta` partners. No directory-wide permission is implied.

- `Assets/Scripts/Core/State/ItemDefinition.cs`, `ItemInstanceState.cs`, `InventoryState.cs`, `InventoryContent.cs`, `InventoryDiagnostic.cs`, `RunInventoryState.cs`, `ConsumableEffects.cs` and new `StoneItemContent.cs`, all under that same State directory. Owner-approved scope amendment (2026-11-30): `Assets/Scripts/Core/State/RunState.cs` only to reset the new split-identity sequence alongside inventory on a new run.
- `Assets/Scripts/Core/Board/State/GroundItemState.cs` and `BoardState.cs`; quantities remain item state rather than physics data.
- `Assets/Scripts/Core/Turns/Contracts/ManageInventoryCommand.cs`, `QuickPocketCommand.cs`, `GroundPickupCommand.cs`, `InventoryEvents.cs`, `CommandRejectionCode.cs` and new `StoneThrownEvent.cs`, all under that same Contracts directory.
- `Assets/Scripts/Core/Turns/Resolution/TurnResolver.cs`, `TurnResolver.Inventory.cs`, `TurnResolver.Quick.cs`, `TurnResolver.Pickup.cs`, `InventoryDraft.cs`, `QuickPocketQuery.cs`, `GroundPickupQuery.cs` and new `StoneThrowQuery.cs`, all under that same Resolution directory.
- `Assets/Scripts/Core/Persistence/Dto/RunStateV9Dto.cs` and `Mapping/RunStateV9Mapper.cs` (new), `Mapping/RunStateMapper.cs`, `PersistenceJsonSerializer.cs`, `Storage/SaveMigration.cs` and `Storage/FileSystemSaveStore.cs`. Historical v1-v8 document definitions/mappers remain unchanged.
- `Assets/Scripts/Presentation/Runtime/GroundPickupContent.cs`, `BoardRuntime.cs`, `LegacyBoardRuntimeComposer.cs` and `BlueprintBoardRuntimeComposer.cs`, for trusted content/normal composition only; no prototype grant in normal runs.
- `Assets/Tests/EditMode/InventoryStateTests.cs`, `InventoryTurnTests.cs`, `QuickPocketTests.cs`, `GroundPickupTests.cs`, `PersistenceDtoTests.cs`, `PersistenceStorageTests.cs`, `ListenerTurnTests.cs` and new `StoneLureTests.cs`, all under that same EditMode directory.
- Owner-approved test amendment (2026-11-30): `Assets/Tests/PlayMode/QuickPocketPresentationTests.cs` only to update the current writer assertion from schema 8 to 9; retain the exact ownership/draft-exclusion assertions and rerun the same integration filter.
- `Docs/GameDesignContract.md`, `Docs/Testing.md` and `Docs/TechnicalRoadmap.md` for accurate mechanics, persistence and acceptance records.

Scenes, prefabs, published generators/content layouts, tools, packages, settings and protected agent configuration remain excluded. A newly discovered required owner outside this list requires explicit scope amendment before editing.

**Acceptance criteria:** Preview allocates no emissions or authoritative split identities and changes no quantities/state. Each accepted throw consumes one unit; an accepted quick/primary, ground-pickup or bag command pays its existing shared cost once and records exact landing footprints heard by Listeners. Two bag throws may consume two units from one pile without creating a second turn. Explicit split/merge/partial Store preserves the sum of remaining units and stable ownership; Discard removes its whole pile. Invalid/out-of-range/blocked/stale/depleted attempts cost nothing, emit or age nothing and run no enemy phase. The locked intent still executes or is explicitly blocked under its original rule; only the next plan uses the new signal. Inaudible impacts preserve memory; a later audible footstep supersedes the lure; expiration does not revive an older signal. Shamblers remain unchanged. Terminal ordering and one-resolution semantics are preserved.

**Test plan:** Focused EditMode range/obstacle/target/quantity/stale-state matrices; 1..5 capacity, overflow, two uses from one pile, merge/split conservation, partial Store/remainder identity, whole-pile Discard and rejected allocation checks; concrete quick/bag/ground sequences for costs, hearing-at-emission, multiple Listeners, locked-action timing, later movement noise, expiration, starvation and clone/reset isolation. Assert exact cells, quantities, event order and plans. Run isolated v9 round-trip, v1-v8 migration, malformed quantity, incompatible-content, future-schema and backup/recovery cases; no player saves.

**Save and compatibility impact:** Add run schema v9 for required pile quantities and stable split allocation state; profile schema v2 stays unchanged. Strictly migrate v1-v8 carried items to quantity 1, preserving identities and all pre-existing run fields. Validate quantities/content and isolated backup recovery. Repeated Continue restores the committed quantities without any new grant or refill; new runs do not erase profile knowledge. Historical v1-v8 mappers remain frozen and no exact-turn resume is added.

**Required evidence:** Command/event order, accepted/rejected state matrix, exact focused compilation/test results and supply/reset/compatibility evidence. No human-readability or production-rollout acceptance is claimed here.

---

## `M5.10` - Shared stone aiming and landing-noise preview

**Status:** `Done` (2026-11-30) - shared aiming, pile controls and guarded replay implemented. Final focused graphics PlayMode is 83/83 passed, including desktop/portrait raster, visible locked-intent smoke and Submit/transfer regressions. Independent review was unavailable (`TypeError: terminated`, client request `5475daf1-fa3c-404f-810e-008b51ce48b8`); explicit Lead self-review completed with no open material finding. Human comprehension remains M5.11.
**Priority:** P1 after M5.9.
**Related contract:** M5.8 stone rules and sections 10, 11.3.2, 12 and 18.

**Rationale:** The player must distinguish where the stone lands, who can hear it and when the new signal can affect a Listener. A correct remote emission is insufficient if aiming suggests an immediate enemy redirection.

**Current behavior:** The shared picker targets existing entities and shows action consequences. Throwing also needs explicit landing-cell selection without requiring a pre-existing entity on every legal cell.

**Expected outcome:** The existing interaction/input flow supports free stone aiming, a legal landing-cell highlight, the exact impact hearing footprint, stock/cost feedback and one guarded confirmation in the controlled prototype.

**Scope:** Extend the shared query/picker boundary to cell targets using M5.9 validation. Support pocket throws, ordered bag-use targets, ground Use now targets, quantity badges, explicit partial Store, and bag split/merge controls without optimistic quantity mutation. Show the landing point, legal range, shared noise footprint, remaining quantity and central action/stone costs before confirmation. Distinguish existing locked intents from the lure and subsequent investigation. Replay accepted impacts/quantity changes in event order; any flight animation is cosmetic. Preserve normal pause/modal/animation ownership and normal-run supply remains disabled.

**Non-goals:** A second input/resolver/AI path, fake target entities on empty cells, a physics projectile, recalculating enemy plans for preview, final VFX, a broad tutorial, production loot or rebuilding the already implemented backpack UI.

**Dependencies:** `M5.9`; existing shared targeting, retained-intent and noise presentation contracts.

**Allowed file area:** Closed project-relative scope: `Assets/Scripts/Presentation/Runtime/InventoryScreenPresenter.cs`, `InventoryUiModel.cs`, `InventorySessionPresenter.cs`, `QuickPocketPresenter.cs`, `GroundPickupPresenter.cs`, `PcCommandSource.cs`, `BoardRuntime.cs`, `BoardEventPresenter.cs`, `CommandPresentationPipeline.cs`, `Interaction/InteractionPresenter.cs`, `Noise/BoardNoisePresenter.cs` and new `StoneAimPresenter.cs`, all under that Runtime directory; `Assets/Tests/PlayMode/InventoryUiPresentationTests.cs`, `InventorySessionPresentationTests.cs`, `GroundPickupPresentationTests.cs`, `NoisePresentationTests.cs` and new `StoneLurePresentationTests.cs`, all under that PlayMode directory; `Docs/Testing.md` and this roadmap. New C# files permit their Unity-generated `.meta` partners. Reuse existing item art for the prototype; no scene, prefab, audio, generated bitmap, generator, package, settings or protected configuration mutation is authorized. Domain corrections stay on M5.9's already enumerated owners and require affected validation again.

Owner-approved scope amendment (2026-11-30): `Assets/Scripts/Presentation/Runtime/HUD/ToolHudPresenter.cs` only for pocket quantities and routing its existing stone click to the shared aiming owner. No hotbar layout or unrelated tool behavior change is authorized.

**Acceptance criteria:** Aiming, selection changes and cancellation spend nothing and do not advance noise/enemies. Confirmation submits at most one command; stale stock/targets are revalidated, not optimistically consumed. The preview, emitted event, displayed footprint and Listener hearing use the same model. Locked intents remain visible and unchanged until their scheduled execution. Result and stock remain correct with animation on/off and interrupted presentation; recovery never repeats the throw. Cancel, pause, terminal outcomes, board replacement and disposal release only owned input blocks. Landing/range/intent cues are readable without audio or color alone and do not obscure inspectable board cells.

**Test plan:** Focused graphics-enabled PlayMode selection/confirm/cancel/rapid input, invalid target/depleted supply, pause and lifecycle cases; compare displayed cells against the event/hearing footprint and assert one Resolve/stone/cost. Check desktop and narrow portrait layouts, nonblank markers, animation parity and no overlapping controls. Perform a controlled Editor smoke; unavailable/manual-only results remain explicitly Not run.

**Save and compatibility impact:** Aim drafts, previews and cosmetic flight state are transient. Presentation never changes persisted supply or adds a checkpoint; M5.9 owns the committed resource result.

**Required evidence:** Exact automated results, preview-versus-event footprint assertions, desktop/portrait visual checks and a smoke sequence showing the locked action followed by the next investigation. Human comprehension remains M5.11.

---

## `M5.11` - Small stone-lure puzzle and prototype verdict

**Status:** `Done` (2026-12-02) - owner **Accept** for the controlled stone-lure prototype. The owner confirmed deliberate diversion/passage, legal-cell throwing and storage into new/existing piles, and explained the isolated inaudible landing. The completed real session reaches the exit in six paid actions with one thrown stone, health 100, satiety 94 and seven stones after collection. Earlier incorrect prediction, blocked attempt and post-exposure clarification remain recorded. Graphics PlayMode passed 23/23 with full results; live EditMode aggregate passed 44/44 (17 detailed cases retained across reloads), with the new Listener case separately passed 1/1. Explicit Lead self-review follows the recorded review-service failure. This does not authorize production supply or claim blind/population comprehension.
**Priority:** P1 after M5.10.
**Related contract:** The accepted M5.8 rules, section 11.3.2 and the knowledge-first manipulation goal.

**Rationale:** The prototype is worthwhile only if players can deliberately create a passage window with a limited lure, rather than merely observe a zombie moving toward a marker.

**Current behavior:** M5.9-M5.10 provide mechanical and presentation evidence. The isolated fixture supplies the real passage, collectible piles, inaudible and overwritten examples. Owner feedback repaired confusing boulder-shaped pickups, invisible invalid targeting, overlapping range colors and the short lure lifetime. The owner then completed the passage and accepted the corrected behavior. The earlier blocked attempt, incorrect initial prediction, post-outcome correction, explicit hints and limited single-owner scope are preserved in [Testing.md](Testing.md#m511-playable-stone-passage-and-owner-protocol); they are not rewritten as blind successes.

**Expected outcome:** A small controlled board with a Listener guarding a passage, finite stones and a legal lure route supports an owner Accept/Revise/Defer decision based on actual play.

**Scope:** Author one reproducible playable test fixture and a few parameter variants, including an inaudible landing and a later footstep that replaces the lure. Start with exactly three carried stones and explicit collectible ground piles. Demonstrate a complete intentional diversion-and-passage sequence through the real controller and record exact starting state, commands, quantities, costs and retained plans. The owner accepted one personal moderated playtest as limited evidence: predict delayed reaction before reveal, choose an audible landing, pass deliberately, and explain an inaudible/overwritten lure. Record actual attempts and a dated owner Accept/Revise/Defer; do not infer a population rate or fabricate missing observations.

**Non-goals:** Production generator changes, randomly mandatory stones, campaign rebalance, expansion into combat, a replacement for M4.9/M6.6/M8.8 human gates, or scent/wind implementation.

**Dependencies:** `M5.8`-`M5.10` with focused mechanical validation complete. Human sessions and the owner verdict are required to close this card; automated play does not substitute for them.

**Allowed file area:** Closed project-relative scope: `Assets/Tests/EditMode/StoneLureTests.cs`, new `Assets/Tests/EditMode/StoneLurePrototypeLauncher.cs`, `Assets/Tests/PlayMode/StoneLurePresentationTests.cs`, new `Assets/Tests/PlayMode/StoneLurePuzzleFixture.cs`, `Docs/Testing.md` and this roadmap. New C# files permit only their Unity-generated `.meta` partners. The launcher/fixture must reuse the existing isolated sandbox/real controller, not modify production scenes, saves, AI or content distribution. Captures stay outside the repository; no separate successful validation report is required. Material implementation repairs return to the owning M5.9/M5.10 scope and rerun affected checks.

**Owner correction amendment (2026-12-01):** The reported invisible cursor and sideways U marks authorize a local M5.10 presentation repair in `Assets/Scripts/Presentation/Runtime/StoneAimPresenter.cs` and its existing M5.11 PlayMode test. Keep the cursor visible and gray on forbidden cells, stop at board bounds, disable illegal confirmation and close range outlines. This adds one source path to the closed scope; throw rules, impact events, AI, assets and supply remain unchanged.

**Owner tuning amendment (2026-12-02):** Keep legal landing outlines orange and use the menu's blue accent (`#32A4A4`) for hearing. Increase stone impact lifetime from two to four accepted commands under the same aging rules; other noise and enemy cadence remain unchanged. The action label must read the authoritative parameters. Add `Assets/Scripts/Core/Turns/Resolution/StoneThrowQuery.cs` and `Docs/GameDesignContract.md` to the closed scope, with focused lifetime, Listener and two-color raster regressions in the existing test files. This is prototype tuning, not production-supply approval or a final owner verdict.

**Acceptance criteria:** The authored solution uses the real command/resolver path and finite stock, without hidden replanning or special fixture AI. Tests cover the full successful sequence and explicit rejected/inaudible/overwritten-lure cases. Real sessions use predeclared criteria; report actual counts, predictions, passage outcomes and explanations without converting missing data into Pass. The owner records Accept, Revise or Defer. Accept validates the prototype only and produces a separately scoped production-supply/integration proposal; it does not silently activate random drops or make stones necessary for a mandatory exit.

**Test plan:** Focused deterministic EditMode command-sequence regression, graphics PlayMode end-to-end fixture and a moderated small playtest. Verify zero-stock behavior and an ordinary tool-free exit on production-regression fixtures. Keep required automation and human evidence distinct; revise and rerun affected checks after any rule change.

**Save and compatibility impact:** Test supply and profiles use isolated fixtures/temp storage, never the player's profile. No new persisted fields, published layout versions or reset semantics beyond M5.9 are introduced.

**Required evidence:** Reproducible puzzle/solution, exact automated results, anonymized observed outcomes, remaining defects and dated owner verdict with a concrete next action. No human outcome is recorded by the act of planning this card.

**Acceptance and next action (2026-12-02):** Accept applies only to this finite-supply prototype. Propose a separately approved optional production-supply/integration task: decide which existing supply sources may offer stones and their quantity/budget policy, then reuse the existing pickup, stack and throw paths. Its closed scope must include deterministic source/budget tests, no grants or refills on Continue, compatible committed inventory and a tool-free mandatory-exit regression. The supply policy is an unresolved owner decision; no generator, drop rate, starting grant, new branch for implementation or production rollout is activated by this closeout.

**Follow-up decision (2026-12-02):** The owner resolved the source question: stones simply lie on the ground like food. M5.12 below is the concrete normal-game integration task. No separate source-system design or new prototype verdict is required. This later decision does not rewrite the limited acceptance of M5.11.

---

## `M5.12` - Ordinary Ground Stones In Normal Games

**Status:** `Done` (2026-12-03) - ordinary ground stones are integrated into normal games; focused validation passed and independent read-only review returned Accept.
**Priority:** P1 after M5.11; the owner explicitly requested this continuation.
**Related contract:** Section 12.1, the 2026-12-02 normal-game supply decision, and the existing item/pickup rules.

**Rationale:** The accepted throw already works. Normal play needs actual stones on the ground, not another supply mechanic or a test-only grant.

**Starting behavior:** The isolated M5.11 fixture contained collectible piles. The ordinary generated-board catalog and configuration did not place `consumable.stone`; registering its use effect alone did not make it appear in normal games. M5.8-M5.11 remain Done.

**Expected outcome:** A normal generated board can contain visible stone pickups. The player can leave them, store them in a new slot or existing stone pile, and throw them through the already accepted pocket/bag/ground flow.

**Scope:** Register the existing stable stone definition as an ordinary Item-layer resource, and place it through the existing resource-budget/placement pipeline alongside food. Use a separate stone count band so existing food and medical bands remain unchanged. Start with ordinary single-stone pickups; carried piles retain the accepted 1..5 capacity. Record the small configurable spawn-count range with the implementation rather than introducing another distribution subsystem. Use deterministic gameplay generation and the existing item manifest/identity. Provide a small-stone visual distinct from pushable boulders in normal board materialization, without depending on test fixture code. Advance the ordinary generation version for the new distribution and preserve all published older versions and fallbacks.

**Non-goals:** A free starting inventory, refills on board entry or Continue, special fixed sources, crafting, mining, enemy drops, recoverable thrown stones, a new equipment slot, changes to food rewards or budgets, altered enemy AI, or another targeting/pickup system. Stones cannot become required for a mandatory exit. Do not reopen M5.8-M5.11 or unrelated inventory/route tasks.

**Dependencies:** M5.8-M5.11 Done, including the owner's Accept verdict. Reuse the current stone item/effect, stack, persistence and ground-pickup implementations.

**Allowed file area:** Closed initial project-relative implementation scope: `Assets/Scripts/Presentation/Runtime/OrdinaryBoardContent.cs`, `Assets/Scripts/Presentation/Runtime/GroundPickupContent.cs`, `Assets/Scripts/BoardManager.cs`, `Assets/Scripts/Core/Generation/OrdinaryBoardGenerator.cs`, `Assets/Scripts/Core/Generation/Pipeline/BoardGenerationPipeline.cs`, `Assets/Scripts/Core/Generation/Pipeline/OrdinaryBoardFallbacks.cs`; existing `Assets/Tests/EditMode/OrdinaryBoardGeneratorTests.cs`, `Assets/Tests/EditMode/BoardGenerationPipelineTests.cs`, `Assets/Tests/EditMode/BoardGenerationSeedSeriesTests.cs`, `Assets/Tests/EditMode/PersistenceDtoTests.cs` and `Assets/Tests/PlayMode/StoneLurePresentationTests.cs`; `Docs/GameDesignContract.md`, `Docs/BoardGeneration.md`, `Docs/Testing.md` and this roadmap. A minimal new runtime pile-view helper and its Unity-generated meta may be added only if needed to keep collectible presentation reusable. Enumerate its exact path before the first implementation edit. No scene/prefab, package, ProjectSettings or protected agent-configuration changes are included. Any additional owner must be identified and explicitly added to scope before editing, not changed opportunistically.

**Owner-approved scope amendment (2026-12-03):** Add `Assets/GameData/World/prototype-world.json`, `Assets/Scripts/Core/Session/BoardAddressFactory.cs`, `Assets/Scripts/Core/Session/RouteTravelService.cs` and `Assets/Scripts/Core/Generation/BoardPoolPublication.cs`. These owners still publish or cap ordinary version 6. Advance new ordinary route segments to version 7 while retaining saved versions 1..6, pinned historical openings and legacy RNG behavior. No world topology, landmark, save schema or checkpoint change is authorized. Reuse the already allowed test files.

**Owner-approved test amendment (2026-12-03):** Add `Assets/Tests/EditMode/WorldDefinitionTests.cs` only to update the two frozen ordinary-generation expectations from version 6 to 7. Preserve its topology, registry and landmark assertions.

**Acceptance criteria:** New-version normal boards actually contain stones when their configured count requests them, on reachable walkable cells without overlapping actors, obstacles or other items. Counts, IDs and the resource manifest agree, including retry/fallback output. Stone placement leaves existing food/medical bands and their rewards unchanged. Entering a stone cell uses the same conscious pickup decision as food; Use now consumes one, Store fills a named new/existing pile up to five, excess retains its ground identity, and Leave/cancel/stale/rejected decisions lose nothing. Collected stones can be thrown from the existing interfaces, with range 3, strength 4 and lifetime 4. Collectible art cannot be mistaken for a full-cell pushable boulder. Continue preserves old generation identities and committed inventory without adding or refilling stones. Ordinary exits remain reachable with no stones.

**Test plan:** Focused EditMode deterministic repeated seeds, manifest/count/placement assertions, unchanged food bands, representative ordinary segments and valid fallback output; retain old-version generation fixtures. Focused PlayMode on an actual normal generated board covers visible stone pickup, Store into empty/existing piles, partial remainder, Leave/cancel and one throw through the real coordinator. Check current save round-trip/Continue and no-grant behavior using isolated storage. Include desktop/portrait visuals and an ordinary tool-free exit regression. Do not run full authoring-window suites or a new benchmark as a substitute for these checks.

**Save and compatibility impact:** Reuse the existing run schema 9 quantities and split identities; no profile change, player-save reset or new checkpoint is planned. New generation is versioned independently so a saved older board does not silently acquire a different layout or supply. If implementation reveals a required persistence-format change, stop and agree that change before writing it.

**Implementation (2026-12-03):** From baseline `565379d` on `M5/12/GroundStoneSupply`, with only the permitted automatic settings symbol present locally. Ordinary version 7 is published on new normal routes with a separate `stones` band of `0..2` initially visible single-stone pickups, existing deterministic placement/manifest and no Food reward. Both fallback topologies honor requested positive counts. Production BoardManager renders a `0.3`-unit sprite-only pebble from existing included art; no helper, asset, prefab or scene was added. Existing pickup, aiming, stack and persistence owners remain unchanged. Saved ordinary versions 1..6, the historical opening, legacy RNG and committed stock are retained without grants/refills.

**Validation (2026-12-03):** Current focused gates passed: generation/fallback 10/10, publication/Continue compatibility 12/12, world 26/26, stone PlayMode 32/32 including real normal-board pickup/throw, partial transfer, isolated on-disk next-board Continue, tool-free exit and desktop/portrait raster. Runtime regression also passed persistence 167/167, travel 55/55 and stone domain 44/44. The broader generator batch retains nine old food/pinned-version failures and the pipeline fixture one old `ContentDefinitionMismatch`; both reproduced without stone registration and are not represented as a clean full suite. Independent configured reviewer returned Accept with no material findings. All baseline paths outside the approved scope were preserved, all existing meta files remained unchanged and no new project files were introduced.

**Required evidence:** Exact configured stone count range, new/retained generation versions, deterministic seeds and fallback results, food-band preservation, real normal-game pickup/throw/Continue evidence, focused test counts and current visual checks. Lead implements and validates; independent read-only review follows when available, otherwise disclose the existing review-service failure and explicit self-review. Implementation must not be reported Done merely because this card or its branch exists.

---

# M6 — Landmark z głazami, płytami i bramami

---

## `M6.1` — Format ręcznie przygotowanego szablonu landmarku

**Status:** `Done` (2026-10-16)

**Priorytet:** P1  
**Powiązany kontrakt:** sekcje 7.1, 14 i 16.

**Rationale:** Pierwsza zagadka ma być kuratorowana i automatycznie sprawdzalna, nie generowana jak pełny Sokoban. Szablon danych pozwala tworzyć warianty bez osobnej minigry i bez ręcznej logiki sceny.

**Starting behavior:** The world already supports a textual `landmark` place kind, but lacked an authored template format, validated segment assignment and conversion to the shared blueprint/state contract.

**Oczekiwany rezultat:** `LandmarkTemplate` opisuje blueprint, cele/rezultaty, dozwolone warianty i wymagania walidacji przy użyciu stable IDs. Template identity is independent from node identity and can be assigned to a stable route segment.

**Zakres:** Data format, loader, validator strukturalny i jeden pusty/sanity fixture w grafie dnia około 5. Do not encode the assumption that every node owns exactly one board instance.

**Non-goals:** Bez mechaniki głazów/bram, proceduralnego układania puzzla, osobnej sceny minigry i finalnego contentu.

**Zależności:** `M4.6` i `M2.1`.

**Dozwolony obszar plików:** Core Landmarks/World/Generation, GameData/Landmarks, tests.

**Kryteria akceptacji:** Szablon buduje ten sam BoardState co zwykła plansza; ma co najmniej dwa nazwane outcomes; invalid references są raportowane; wymagane narzędzie musi być guaranteed albo opcjonalne.

**Plan testów:** EditMode load/validation/stable ID/round-trip template→blueprint.

**Wpływ na save i kompatybilność:** Run data identifies the landmark by its active `BoardAddress` plus stable template/variant ID and records the outcome at the completed-board boundary. Future replay uses the same identity after M9.7 acceptance. Destination node arrival remains the route-flow consequence of completing the final segment; no node ID is used as board identity.

**Wymagany handoff:** Schemat szablonu i przykład dwóch outcomes bez implementowania rozwiązania.

### Implementation Outcome - 2026-10-16

The owner explicitly authorized M6.1 before the planned M4.9 human sessions, without accepting
that pending gate or authorizing later cards. Implementation started from clean baseline
`f81799c928fc3b015989ddf603a79092024e61b9` on `M6/1/ManualBoardSchema`, Git root
`D:/Repos/HallowBlaze`, with direct Lead implementation and no Developer delegation.

`Core.Generation.Landmarks` now owns immutable template/variant/outcome declarations, a strict
authoring schema v1 loader against the existing content catalog, and validated final-segment
assignments. It builds the same `BoardBlueprint` and independent `BoardState` as ordinary boards,
retaining the exact full `BoardAddress` alongside template ID/version and variant ID. Missing or
conflicting content, goals, sources, IDs, versions and placements reject before publication.
A mandatory tool requirement must identify a matching, observable initial spawn in every allowed
variant, statically accessible before an exit; optional tool-dependent outcomes need no promise.
This structural check is not a dynamic puzzle solver or proof of tactical survival.

The [schema and two-outcome example](BoardGeneration.md#m61-authored-landmark-templates) use a
separate sanity world: five edge-based days, eight boards, and the final of two inbound day-five
segments assigned to `landmark.sanity` / `base`. `arrival.safe` and `arrival.alternate` are named
tool-free exit declarations, not executed solutions, rewards or saved outcomes. The fixture is
not registered in production gameplay. Run v4 round-trip reconstructs the same addressed fixture
against its frozen assignment; profile v2 is unchanged. M6.4 activation still requires compatible
explicit selected template/variant and completed-outcome persistence before a real puzzle can
ship; no mid-board save or automatic migration is introduced by this format-only card.

Unity 6000.3.21f1 passed final full EditMode 1108 tests with only the existing Explicit generation
milestone skipped, full graphics PlayMode 169/169 and final landmark tests 39/39. Coverage includes
catalog/reference failures, immutable and deterministic reconstruction, whole-graph validation,
the ordinary validator, concrete per-variant tool guarantees, fixed-source parity and existing
run-save/address compatibility. Independent Reviewer returned PASS for model/loader/structure and
segment/fixture/compatibility scope. Nonblocking source/optional-guarantee test suggestions were
covered before the final full EditMode run. Scope, metadata/GUID, editor diagnostics, documentation
and whitespace checks passed. Existing world/generator publications, scenes, prefabs, settings,
packages and persistence DTOs are unchanged. M4.9 remains Pending. At that closeout, M6.2 remained
Planned and required the separate owner authorization recorded below. No commit or push was performed.

---

## `M6.2` — Pchanie głazów w wspólnym resolverze

**Status:** `Done` (2026-10-17)
**Priorytet:** P1  
**Powiązany kontrakt:** sekcje 9, 10 i 14.

**Rationale:** Głaz ma być systemową przeszkodą używaną w normalnej siatce, a nie skryptem poziomu. Pchanie musi respektować tę samą walidację, koszt i kolejność tury.

**Obecne zachowanie:** Przeszkody są statyczne lub posiadają HP w widoku; brak domenowego akcji push.

**Oczekiwany rezultat:** `PushCommand` albo jednoznaczny wariant `Interact` atomowo przesuwa gracza i głaz, jeśli pole za nim jest legalne.

**Zakres:** Boulder state, walidacja łańcucha o długości jeden, events, presenter i wpływ na path/reachability.

**Non-goals:** Bez pchania wielu głazów, ciągnięcia, fizyki rigidbody, bezwładności i narzędziowej siły.

**Zależności:** `M5.1` i `M3.2`–`M3.6`.

**Dozwolony obszar plików:** Core Obstacles/Turns/Board, Presentation, prefab boulder i tests.

**Kryteria akceptacji:** Zablokowane pchnięcie jest darmowe; poprawne zużywa jedną turę; gracz/głaz nie zajmują konfliktowych pól; AI/path query widzi nową pozycję natychmiast.

**Plan testów:** EditMode wolne/blokada/krawędź/aktor/płyta; PlayMode synchronizacji dwóch animacji i rapid input.

**Wpływ na save i kompatybilność:** Tylko BoardState; brak mid-board save.

**Wymagany handoff:** Macierz legalności pchania i event order.

**Implementation and acceptance (2026-10-17):**

The owner explicitly requested M6.2 and combined Lead/Developer/Reviewer work from clean
baseline `8a2bf0339ab5cdb14948927f0e52d4a341bd27a9` on `M6/2/BoulderPushing`, Git root
`D:/Repos/HallowBlaze`. This was direct implementation and self-review, not independent review.
The request authorizes this card before M4.9's planned human sessions; it does not close that
gate or authorize M6.3.

Explicit `Interact` action `push-boulder` accepts only authored `landmark.boulder` content.
BoardState prevalidates both cells and atomically advances the player and single boulder;
blocked, stale, diagonal, occupied, exit and out-of-bounds cases are free. The shared resolver
charges one ordinary action without tool charges, then emits interaction noise at the advanced
player cell. One `BoulderPushedEvent` carries both movements for a shared animation clock.
Cancellation recovers both views without resolving/refunding. Existing locked intents see
new occupancy and wait when blocked; fresh path queries use the freed cell immediately.
The [legality matrix and event order](Testing.md#m62-boulder-pushing) document the contract.

Both legacy and blueprint composition use the same action. Unity-authored one-cell PNG/prefab
is visual-only, without physics, missing scripts or inferred rules. Walkable plate-like terrain
is an occupancy test only; plate/gate activation remains M6.3. Published generators, template
activation, scenes, packages/settings, run v4 and profile v2 are unchanged; no mid-board save.

Unity 6000.3.21f1 passed full EditMode 1140 tests with only the existing Explicit generation
milestone skipped, and full graphics PlayMode 174/174. Focused domain 31/31, prefab 1/1,
composition 29/29 and presentation 5/5 passed. Tests cover cardinal/edge/overflow/occupancy,
clone/stale/replay rejection, one cost and terminal/phases, immediate path/retained intent,
both composers, concurrent animation, rapid input, cancellation and real-sprite captures
at 1280x720 and 320x640. Self-review found no remaining M6.2 blocker; no independent verdict
or human-playtest result is claimed. M4.9 remains Pending. At that closeout, M6.3 remained
Planned and required the later explicit owner request recorded below. No commit or push was performed.

---

## `M6.3` — Płyty i bramy jako stan domenowy

**Status:** `Done` (2026-10-18)
**Priorytet:** P1  
**Powiązany kontrakt:** sekcje 10 i 14.

**Rationale:** Stan bramy musi wynikać z planszy po każdej mutacji i być znany resolverowi przed wykonaniem intentu. Animator nie może decydować, czy pole jest przechodnie.

**Obecne zachowanie:** Brak plates/gates; analogiczne przeszkody opierają stan na komponentach widoku.

**Oczekiwany rezultat:** Płyta obserwuje aktora/głaz według jawnej reguły, brama ma stable link ID i stan open/closed, a zmiana emituje event przed kolejną fazą.

**Zakres:** Definitions/state, recompute trigger, wiele płyt do jednej bramy według wybranej konfiguracji, walkability i presentation.

**Non-goals:** Bez złożonych obwodów logicznych, timerów, kolorowych kluczy, fizycznych jointów i ukrytych połączeń.

**Zależności:** `M6.2`.

**Dozwolony obszar plików:** Core Landmarks/Board/Turns, presentation prefabs, tests.

**Kryteria akceptacji:** Model i widok zawsze zgadzają się; zejście z płyty aktualizuje bramę; intent w zamknięte pole staje się `Wait` bez replanu; link errors wykrywa validator.

**Plan testów:** EditMode actor/boulder enter/leave, multi-plate rule, intent invalidation; PlayMode animation disabled/enabled.

**Wpływ na save i kompatybilność:** Tylko BoardState.

**Wymagany handoff:** Jawna logika wielu płyt i chronologia events względem faz tury.

**Implementation and acceptance (2026-10-18):**

The owner explicitly requested solo M6.3 implementation, validation and self-review from
clean baseline `06a7072a45a48f5287fe5947a8ea7b8274c8febb` on the existing
`M6/2/BoulderPushing` branch, Git root `D:/Repos/HallowBlaze`. No subagent or independent
verdict is claimed. This card-specific continuation does not close M4.9's Pending human
gate or authorize M6.4.

Fixed plate/gate terrain has stable explicit link IDs, immutable definitions and BoardState
snapshots. Each plate declares Actors/Boulders/ActorsOrBoulders; each gate declares All/Any
over matching plates, with several gates permitted per link. Successful occupancy mutations
recompute pressure and walkability before returning; atomic push recomputes once. Closure
blocks entry without crushing/displacing occupants. Events follow the causal effect, with
changed plates before changed gates and before the next enemy opportunity. Shambler and
Listener retained steps into closed gates Wait without replan. Both composers reject invalid
links before publication and derive initial state before planning. See the
[rule and event-order matrix](Testing.md#m63-plates-and-gates) and
[accepted contract](GameDesignContract.md#141-plate-and-gate-rules).

Two Unity-authored visual-only prefabs use distinct bitmap states and visible link/rule
labels. Replay uses historical event snapshots; setup/cancellation recovery synchronizes
from the domain, without another resolution or cost. Full EditMode passed 1169 tests with
only the existing Explicit generation milestone skipped; full graphics PlayMode passed
181/181. Domain 27/27, prefab 2/2 and presentation 7/7 cover pressure categories, All/Any,
multiple gates, enter/leave, clone, free rejection/lifetimes, terminal/environment order,
sequential enemies/Listener, immediate path/hearing, both composers, animation parity,
rapid input, snapshot order and cancellation. Real-prefab text/pixel checks passed at
1280x720 and 320x640. Self-review found no remaining M6.3 blocker. Run v4/profile v2,
published generators, template JSON/activation, scenes, settings and packages are unchanged.
No dynamic solvability or human-playtest verdict is claimed. No commit or push was performed.

---

## `M6.4` — Pierwszy landmark dnia około 5

**Status:** `Done` (2026-10-20)
**Priorytet:** P1  
**Powiązany kontrakt:** sekcje 14 i 20.

**Rationale:** Landmark ma sprawdzić, czy wspólne systemy tworzą ciekawą logiczną kulminację. Jeden starannie przygotowany układ dostarcza więcej wiedzy niż wiele niesprawdzonych losowych puzzli.

**Obecne zachowanie:** Mechaniki są dostępne, lecz nie istnieje pełny authored puzzle z trasą podstawową i alternatywnym kosztem.

**Oczekiwany rezultat:** Landmark uses boulders, plates, gates, at least one zombie, and an optional tool; it has at least two meaningful outcomes/solutions and a path that does not require random loot. In the route-leg model it is authored as the final segment of the inbound edge unless a later contract explicitly requires a separate day.

**Zakres:** One template, rewards/consequences through stable content/item IDs, segment entry/final arrival at the landmark node, presentation, and clear goal information.

**Non-goals:** Bez pełnej proceduralności, dziesiątek wariantów, jedynego poprawnego rozwiązania i nowych reguł działających tylko na tym poziomie.

**Zależności:** `M6.1`–`M6.3` oraz `M5.4` i `M5.5`.

**Dozwolony obszar plików:** GameData/Landmarks, potrzebne art/prefabs/scene presentation, localization/UI i tests.

**Kryteria akceptacji:** Co najmniej dwa outcomes mają różny koszt; brak narzędzia nie blokuje celu obowiązkowego; zasady są komunikowane przez istniejące UI; ukończenie zapisuje outcome w runie i discovery w profilu, jeśli dotyczy.

**Plan testów:** Manual traversal of each intended route, automated validator, explicit command sequences for every solution, and death/exit tests. Portable replay is conditional on M9.7 acceptance.

**Wpływ na save i kompatybilność:** Stable template/outcome IDs w run/profile; zmiana ID wymaga migracji/aliasu.

**Wymagany handoff:** Diagram układu, lista zamierzonych rozwiązań, kosztów i awaryjnej ścieżki.

**Completion (2026-10-20):** Published `landmark.radio-tower/1/base` only at the final inbound
segment, with shared boulder/plate/gate/zombie/clearing/pickup rules, two outcomes and optional
axe use. The tool-free arrival costs 7 Food; the supply routes cost 12 Food manually or
11 Food plus one axe charge, with one stable concrete +20 Food ration. Two approaches keep
the mandatory exit accessible after bad pushes. Compatible run schema v5 pins selection
before presentation and atomically saves outcome/final arrival; profile v2 discovery follows
existing retryable reconciliation. Old saved arrival layouts retain their generator/seed.
The [layout and cost contract](BoardGeneration.md#radio-tower-landmark) contains the diagram,
explicit command paths, fallback and migration details. Full EditMode passed 1199 tests with
the existing Explicit milestone skipped; graphics PlayMode passed 185/185, including actual
production Continue/outcomes/save failures/death and desktop/portrait art checks. The owner's
explicit solo instruction authorized implementation, validation and self-review; no independent
review or human playtest verdict is claimed. At that closeout, M4.9 remained Pending and
M6.5/M6.6 remained Planned; M6.5's subsequent authorization and acceptance are recorded below.

---

## `M6.5` — Solver rozwiązywalności landmarku

**Status:** `Done` (2026-10-21)
**Priorytet:** P1  
**Powiązany kontrakt:** sekcje 14, 16 i 22.

**Rationale:** Pchanie głazu może bezpowrotnie zablokować stan. Solver wykorzystujący czysty resolver pozwala sprawdzić każdy wspierany wariant bez ręcznego testowania wszystkich sekwencji.

**Obecne zachowanie:** Validator zna strukturę, ale nie dowodzi istnienia sekwencji prowadzącej do celu.

**Oczekiwany rezultat:** Ograniczony BFS/A* enumeruje domenowe stany dla landmarku, znajduje co najmniej jedno rozwiązanie każdego wymaganej rezultatu albo raportuje minimalny failing fixture.

**Zakres:** A solver-local state key with structural equality for deduplication, legal command enumeration, time/state limits, solution-path reconstruction, and template-test integration. This key covers the modeled puzzle inputs; it is not the portable replay hash deferred to M9.7 and requires no replay codec or capture framework.

**Non-goals:** Bez AI podpowiadającego graczowi, optymalnego solvera dowolnego poziomu, generowania puzzli i uwzględniania animacji.

**Zależności:** `M6.4` i `M3.10`.

**Dozwolony obszar plików:** Core Solver, tests, and external validation output. Portable replay sources are not required.

**Kryteria akceptacji:** Every required outcome has a path within budget; an intentionally blocked variant fails. Equal solver-local state keys deduplicate equivalent states, while hash collisions cannot merge structurally different states. Failure context includes template ID/variant/seed. No M9.7 dependency is introduced.

**Plan testów:** Znane małe puzzle, no-solution fixture, determinism i performance budget.

**Wpływ na save i kompatybilność:** Brak; solver używa snapshotów testowych.

**Wymagany handoff:** Liczba odwiedzonych stanów, czas i przykładowa sekwencja dla każdego outcome.

**Completion (2026-10-21):** Offline bounded BFS uses independent board/run/Shambler owners
and the real resolver/controller, preserving retained plans and cadence without initial replan.
Solver-local structural keys deduplicate equivalent states and distinguish forced hash collisions;
unsupported mechanics fail explicitly. Exhaustive failure is separate from state/depth/time limits.
Both published outcomes solve within 50,000 states / 32 commands / 10 seconds and their found
paths execute on fresh owners, including exact pickup rebinding. Arrival visited 219 states in
218 ms; axe supplies 1838 in 606 ms; manual supplies without an axe 1324 in 357 ms in the final
focused run. [Model, limits and paths](BoardGeneration.md#m65-bounded-landmark-solver) and
[test commands](Testing.md#m65-bounded-landmark-solver) document the evidence. Focused EditMode
passed 26/26; full EditMode passed 1225 tests with the existing Explicit milestone skipped.
The initial local attempt failed compilation; the owner then explicitly authorized direct
replacement, validation and self-review. No independent review verdict is claimed. PlayMode
was not rerun for this offline-only change. Run v5/profile v2, runtime composition, authored
content, generators, scenes/prefabs and settings/packages are unchanged. No M9.7 capture/hash/
codec dependency was added. At this closeout M4.9 remained Pending; M6.6 remained Planned
and was not authorized by this card. The later owner request is recorded in M6.6 below.
No commit or push was performed.

---

## `M6.6` — Kuratorowane warianty i bramka landmarku

**Status:** `Done` - owner-recorded `Proceed` on 2026-11-12 with a limited-sample exception.
The owner accepts the available feedback from two external testers plus separate owner
participation and waives further recruitment and missing protocol-specific comprehension
measurements. No full v1 cohort, scored explanation majority or human coverage of every variant
is claimed. Existing technical validation remains unchanged. See the dated decision in
[M6.6 validation](Validation/M6.6.md).
**Priorytet:** P1  
**Powiązany kontrakt:** bramka landmarku z sekcji 22.

**Rationale:** Jeden znany układ traci regrywalność, ale pełna proceduralność jest zbyt ryzykowna. Mała rodzina ręcznie sprawdzonych wariantów daje różnorodność i zachowuje kontrolę jakości.

**Obecne zachowanie:** Jeden landmark może przejść solver, lecz jego decyzje i czytelność nie są jeszcze sprawdzone na wariantach.

**Oczekiwany rezultat:** 3–5 wariantów zmienia początkowe położenia, presję lub reward, każdy przechodzi solver; playtest potwierdza rozumienie kosztu rozwiązania.

**Zakres:** Wariant data, selection przez landmark RNG stream, batch solve i 5–8 sesji playtestowych.

**Non-goals:** Bez losowego przestawiania dowolnego obiektu, nowej mechaniki na wariant, content farm i skalowania planszy.

**Zależności:** `M6.5`.

**Dozwolony obszar plików:** GameData/Landmarks variants, tests i `/Docs/Validation/M6.6.md`.

**Kryteria akceptacji:** Wszystkie warianty mają rozwiązanie i dwa sensowne rezultaty tam, gdzie wymagane; gracz potrafi wyjaśnić konsekwencję; selection jest deterministyczny; brak znanego softlocka.

**Plan testów:** Solve every variant, execute the found command sequence through the real rules with explicit outcome assertions, and conduct manual playtests without solution instructions. Portable replay is additional coverage only after M9.7 acceptance.

**Wpływ na save i kompatybilność:** Run data stores variant ID/seed; future M9.7 must include them once accepted. The profile does not automatically mark all variants as visited.

**Wymagany handoff:** Macierz wariant → rozwiązania → koszt → wynik solvera/playtestu.

**Progress (2026-10-21):** The owner explicitly authorized direct M6.6 implementation,
validation and self-review from clean baseline `b53ac61ea4b7dd5e89bd12b4e6e9af8c01d2605f`
on `M6/6/CuratedVariants`, Git root `D:/Repos/HallowBlaze`. The three fixed variants `base`,
`east-guard` and `north-push` share both outcomes and existing rules. The old base object is
unchanged; new addressed RNG selections are checkpointed before publication, and saved
selections/Continue never reroll. Solver/fresh execution cover both outcomes for every variant
with/without the axe; a reduced geometric audit finds no mandatory boulder softlock. Production
tests cover all variants/outcomes, failed selection/arrival/discovery retries and graphics at
1280x720/320x640. Full EditMode passed 1237 tests with the existing Explicit skip; graphics
PlayMode passed 188/188; focused production passed 7/7. See the
[variant/cost matrix, evidence and frozen session protocol](Validation/M6.6.md).
Isolated pinned saves and neutral previews were prepared, but the exporter is not a game launcher:
interactive storage isolation must be checked before any future live session. At preparation,
participants/sessions were zero and no comprehension result or gate verdict was claimed.
The then-open M6.6/M4.9 human gates are superseded by their 2026-11-12 owner decisions, not by
the automated evidence. This closure does not start M8 or accept M9.7. Run v5/profile v2,
world identities and ordinary generation are unchanged.
The owner separately authorized removing only Unity's generated analytics token and recording
its narrow exception in AGENTS.md. No independent review, commit or push is claimed.

### Bramka M6

M6 jest zaliczony, gdy każdy wspierany wariant przechodzi solver, brak losowego narzędzia nie blokuje celu, istnieją co najmniej dwa sensowne rezultaty, a testerzy rozumieją konsekwencje własnej trasy.

### Visual board authoring proposal - 2026-11-03

The owner asked whether creating many handcrafted boards warrants a visual map editor.
Existing JSON templates, catalogs, validators and the bounded landmark solver are suitable
foundations; the Radio Tower rebuild menu is not a general visual editor. The proposal below
starts with a small Unity Editor tool, not a StarCraft-sized scripting or publishing suite.
The owner approved the small-editor direction and requested assignments to existing routes on
2026-11-03. M6.7 finalizes its bounded data/workflow contract and exact code scopes before Ready;
this documentation task does not start implementation. Plan the tool after the M7 repairs and
before bulk handcrafted M8 content. It does not reopen M6 or block unrelated M8 work.
The owner asked to leave the current Radio Tower board unchanged for now; no layout, reward,
mechanic or readability redesign of that board is included here. M6.6's human gate remains open.
This was the planning state on 2026-11-03; M6.6 later received owner-recorded Proceed on
2026-11-12 under the limited-sample exception. The Radio Tower no-edit scope is unchanged.

---

## `M6.7` - Visual board editor workflow and safe document contract

**Status:** `Done` - documentation contract validated and independently reviewed on 2026-11-12; no editor implementation started.
**Priority:** P2 after the M7 repairs; consider before bulk handcrafted content.
**Related contract:** Sections 9, 11, 14, 21 and 27.2 board/route assignments; existing M6.1 template schema and M6.5 solver contracts.
**Rationale:** Grid painting can reduce repeated map-design work without maintaining scenes or editing coordinates by hand, provided it saves the same data the game loads.
**Current behavior:** Handcrafted JSON templates, catalogs, validators and a bounded solver exist. The Radio Tower reference-rebuild menu is specialized asset plumbing, not general painting/inspection.
**Expected outcome:** The [M6.7 contract](BoardGeneration.md#m67-visual-board-editor-contract) defines create -> paint -> inspect -> validate -> save draft -> assign -> explicitly activate -> isolated travel-test, with closed implementation stages below.
**Scope:** Two schema-1 documents; 8x8 x.y grid and the ten existing Radio Tower catalog definitions; click paint/erase, selection/properties/undo; strict non-destructive import and atomic validated saves; stable composite assignment keys; explicit final-landmark-only placement; immutable publication keys and isolated real-runtime testing. Drag-and-drop is optional. The initial activation target is a sandbox catalog, not production campaign references.
**Non-goals:** Implementation in this card, a full world-graph editor, arbitrary scripts/triggers, automatic campaign publication, new mechanics, generator redesign, asset generation or edits to the current Radio Tower board.
**Dependencies:** The accepted M7 closeout, M6.1/M6.5 and travel contracts. M4.9/M6.6 are Done/Proceed under their recorded limited-sample exceptions; M7.21/M7.26 remain Deferred. No decision/recruitment is reopened.
**Allowed file area:** Only `HallowBlaze/Docs/BoardGeneration.md` and `HallowBlaze/Docs/TechnicalRoadmap.md`, relative to Git root. Runtime, tests, assets, settings, packages and agent configuration are read-only.
**Acceptance criteria:** Complete workflow/data/placement/version matrices; preserved existing identities/fields; actionable cell/field errors; explicit dirty/cancel/failure behavior; no campaign change on Save; two compatible final placements share a template but no mutable state; exact scopes/tests/dependencies for M6.8-M6.10. Intermediate and non-landmark placements are explicitly unsupported, not silently routed through Radio Tower.
**Test plan:** Read-only schema/source/JSON walkthrough of the existing Radio Tower template, placement and world; Markdown structure/links, source-of-truth consistency, whitespace and two-file scope checks. No new Unity tests or editor smoke for a documentation-only card. Future round-trip/travel claims remain implementation gates, not M6.7 results.
**Save and compatibility impact:** Authoring schema 1 and run/profile v5/v2 unchanged. No current Radio Tower data/reference or saved game is modified. Template-only version increments are insufficient for pre-selection saved legs; publication must retain configuration-addressed mappings or refuse activation.
**Required evidence:** [Workflow, supported matrices, failure policy, versioning and reference walkthrough](BoardGeneration.md#m67-visual-board-editor-contract), plus validated closed stages below.

**Baseline (2026-11-12):** Clean Git root `D:/Repos/HallowBlaze`, branch
`M7/DeferredFollowUps`, HEAD `8d87b253586453f90d1ac1a51b39461a5e3553bc`.
The owner explicitly requested a task branch; `M6/7/VisualBoardEditorContract` starts at that
HEAD. No commit/push is authorized by this documentation task. The actual source confirms
that template/placement writers and an isolated draft launcher are missing, and bootstrap is
Radio-Tower-specific; the stages below do not present those as existing APIs.

**Closeout (2026-11-12):** Workflow, supported-data/placement matrices, document failure and
version policies, reference walkthrough and six closed implementation stages are complete.
Schema/source/reference, Markdown links/structure and scope/integrity checks passed. Independent
review found a scene-reload lifecycle contradiction; controlled travel reloads now retain the
sandbox context, while termination revokes it, with explicit bootstrap/travel test gates.
The corrected candidate received independent PASS. No Unity compile/test, live launch or UI
result is claimed for this documentation card; the live Pipeline server was unreachable.
The existing Radio Tower and all earlier owner decisions are unchanged. M6.8a is Ready below;
M6.8-M6.10 implementation does not start automatically. No commit or push was performed.

---

## `M6.8` - Grid painting, object properties and validated template saves

**Status:** `Done` - M6.8a and M6.8b accepted on 2026-11-13; final M6.8b acceptance used explicit Lead self-review after review-service unavailability.
**Priority:** P2 after M6.7.
**Related contract:** [M6.7 data and lifecycle](BoardGeneration.md#editor-supported-data-matrix), existing schema-1 readers and authoritative validators.
**Rationale:** Replace repetitive coordinate editing without creating a second format, rule system or validator.
**Current behavior:** M6.8a provides the Editor-only document/codec/store backend; M6.8b adds the Board Editor window, painting and property UI without changing runtime content.
**Expected outcome:** A Unity Editor window creates/opens supported drafts, paints/erases existing content, edits properties, supports undo/redo and saves valid JSON without scene editing.
**Scope:** M6.8a document/serialization/save contract first, then M6.8b painting/inspection. Use the exact ten-entry palette, all variants/outcomes and 8x8 bounds; no ordinary-only one-exit format. New blank drafts may be incomplete in memory, but only validated schema-1 drafts are saved. Reuse `LandmarkTemplateJson.Deserialize` and existing validator/composer catalogs; the new writer is Editor-only and emits that same schema.
**Non-goals:** New rules, arbitrary scripts/triggers, automatic publishing/repair, a parallel validator, art production, world-topology editing or current Radio Tower edits. Route assignments belong to M6.10, not to painting grid data.
**Dependencies:** M6.7 acceptance; no M6.9/M6.10 runtime prerequisite is needed for M6.8a. The accepted M7 closeout satisfies the repair gate without reopening its deferrals.
**Allowed file area:** The closed stage lists below, plus this card and `Docs/BoardGeneration.md`. New `.meta` companions and new-folder metadata must be Unity-generated; existing metadata stays unchanged. All following stage paths are Unity-project-relative. No wildcard permission to edit runtime, GameData, scenes, prefabs, packages or settings.
**Save and compatibility impact:** No player schema or publishing. Save As retains IDs; Fork explicitly creates a new unpublished identity. Unsupported files stay read-only without destructive conversion.

### M6.8a - Document, deterministic writer and safe saves

**Status:** `Done` - implemented, validated and independently reviewed on 2026-11-13.

**Closed writes:** New `Assets/Editor/BoardAuthoring/HallowBlaze.Editor.BoardAuthoring.asmdef`
(`includePlatforms: Editor`, references only existing Core/Presentation assemblies and the
installed Newtonsoft library), `BoardTemplateDocument.cs`, `BoardAuthoringJson.cs`,
`BoardAuthoringValidation.cs`, `BoardDocumentStore.cs` in that directory;
`Assets/Tests/EditMode/BoardAuthoringDocumentTests.cs` and
`Assets/Tests/EditMode/HallowBlaze.Tests.EditMode.asmdef` (add only the Editor assembly reference);
the two authoring documents. Test JSON/files are created in external disposable storage, not
new production fixtures. The existing runtime reader/validators and catalog are read-only.

**Acceptance:** Separate saved path/fingerprint/dirty/undo state; full structured template and
placement serialization preserving optional absence/null and every variant/ID/field; no editor
metadata in JSON; deterministic bytes; strict reader round-trip; protected-target refusal and
atomic, fingerprint-checked save. Unknown fields/schema/content never become lossy editable data.
Preparing the placement codec is not assignment UI or activation.

**Required checks:** Focused EditMode `BoardAuthoringDocumentTests`: all Radio Tower variants
round-trip through temporary copies; absent/empty pressure arrays and absent/null source/tool
fields; duplicate/miscased/unknown/future-schema rejection; invalid starts/exits/IDs/occupancy/
item bindings/links and mandatory guarantees; deterministic save and no RNG consumption;
cancel, permission/disk-full/replacement fault injection, concurrent external edits and dirty
navigation. Check all original asset hashes unchanged and Editor-only assembly/Player exclusion.
No real player save directory or published-file overwrite is permitted.

**Progress (2026-11-13):** The owner accepted the existing two-document M6.7 changes as the
baseline and explicitly authorized commit/push. They were committed as
`8b8dda295d7ef203d232ae152caf65e7f51a4d09` on `M6/7/VisualBoardEditorContract`; this stage starts
from that clean HEAD on `M6/8a/BoardDocumentAndSafeSaves`, Git root `D:/Repos/HallowBlaze`.
The Lead implemented only the closed M6.8a paths and Unity-generated new metadata. The backend
preserves all variants/fields/optional presence, detached snapshots and undo/redo, delegates
validation to unchanged runtime owners and fences durable atomic draft writes outside project
and player data. Save As needs explicit overwrite consent plus a previewed fingerprint.
The current decoder's first construction error is surfaced directly; full per-variant semantic
reports follow successful construction, not a duplicated raw schema/catalog parser. See the
[implemented backend boundary](BoardGeneration.md#m68a-document-backend). No UI, activation,
test-play or runtime/API/data changes are included. Focused Unity 6000.3.21f1 EditMode validation
passed 58/58 authoring cases and 179/179 with the neighboring template/validator fixtures,
including I/O/cancel/concurrency faults and Player-compilation exclusion.
Independent review found Windows device-path alias bypass and a constructor-context/JSON-path
confusion. Both were corrected with focused regressions: device/extended paths are refused
before I/O, and constructor diagnostics use actual entity/variant paths without guessed layers.
Re-review identified the additional SUBST/drive-letter alias boundary. Windows root/publication
comparisons now use the shared physical volume identity; SUBST/network/ambiguous mappings
are refused. Two real temporary-drive regressions verify protection and exact cleanup in
`finally`. Review also identified unverified case-insensitive non-Windows path semantics;
the store now refuses platforms other than Windows Editor before I/O and uses handle-resolved
Volume GUID identities for existing Windows files/parents. Platform/case-alias regressions
passed. The corrected candidate received independent Reviewer PASS; final scope, metadata,
read-only asset and whitespace checks passed. File storage is Windows Editor-only, with
unsupported platforms and ambiguous mappings refused before I/O. No UI, play mode or campaign
publication result is claimed. M6.8b is the next Ready stage and does not start automatically.

### M6.8b - Window, paint, inspect and undo

**Status:** `Done` - implemented, validated and accepted with explicit Lead self-review on 2026-11-13 after final review-service failure.

**Dependencies:** M6.8a passed/reviewed. **Closed writes:**
`Assets/Editor/BoardAuthoring/BoardAuthoringWindow.cs`, `BoardGridView.cs`,
`BoardPropertyPanel.cs`; existing M6.8a document/validation files only for UI integration;
`Assets/Tests/EditMode/BoardAuthoringWindowTests.cs`; the two authoring documents.

**Acceptance:** New/Open/Save/Save As/Fork, 0.0-7.7 canvas, layer/content palette and previews,
click place/erase/select, properties, variant selection, actionable diagnostics and undo/redo.
One gesture is one undo unit; selection is free; deletion cannot silently orphan or cascade
bindings. Keyboard/pointer actions have equivalent results under contract section 18.1.

**Required checks:** Focused EditMode `BoardAuthoringWindowTests` for coordinate orientation,
per-layer occupancy, ID preservation, atomic dependent deletion, undo-to-clean/redo-to-dirty,
all-variant save and failed-open retention. Actual Editor keyboard/pointer/narrow-window smoke
on an external disposable draft; reopen without hand-editing JSON. No Play Mode or publication
is required for M6.8 acceptance. Drag-and-drop is optional, not a blocker or extra stage.

**Progress (2026-11-13):** The owner requested continuation after M6.8a and retained authorization
for scoped commit/push. Baseline: Git root `D:/Repos/HallowBlaze`, branch
`M6/8b/VisualBoardAuthoringWindow`, HEAD `21a682b330df463ea1e9e0b779df552541ae3ffa`.
Only the documented `SENTIS_ANALYTICS_ENABLED` removal was present and remains outside this
candidate. Closed writes are the four new UI/test sources with Unity-generated metadata, the
document's internal Editor recovery adapter and the two authoring documents.

The callable **HallowBlaze > Authoring > Board Editor** supports New/Open/Save/Save As/
Fork, the ten-entry sprite palette, explicit layers/modes, coordinate-correct painting, typed
properties, all-variant diagnostics and undo/redo. Dependent changes require confirmation and
commit atomically; selection is free. Pending fields commit before pointer/file commands.
Failed IO/navigation and invalid drafts remain intact; serialized/session recovery retains
snapshots/fingerprints/history across reload and unexpected dirty-window destruction. Native
keyboard and pointer actions share the document operations. The narrow layout scrolls without
overlapping panels. See the [implemented workflow](BoardGeneration.md#m68b-visual-board-window).

Unity CLI preflight found no reachable live Pipeline; no second Editor or legacy integration
was used. Unity 6000.3.21f1 graphics EditMode validation passed **200/200**: window 21, backend
58, template 41 and validator 80. The real shown-window smoke exercised pointer, arrow/Enter,
Ctrl-Z/Y, actual 1280px/640px widths, selection-border/nonblank pixel checks and external draft
save/reopen without JSON hand-editing. A separate lifecycle smoke recovered invalid edits and
undo after window destruction. Independent review blocked the initial candidate for stale Open
after an accepted same-file Save, delayed-field loss on tab/context switches, unconfirmed Link/
Spawn ID dependants and incomplete keyboard actions. The Lead corrected all four with focused
regressions, followed by the combined gate above. Escape cancels the identity form immediately;
other deferred actions register before releasing focus. Keyboard smoke now uses bounded waits
for actual Editor state instead of a fixed test-frame count. A deferred inspector action also
refreshes native dirty/diagnostic state, with an actual scroll-to-button pointer regression.
Re-review found mutable delayed brush context, active-layer mismatch and unowned callbacks
after view detachment; the previous Passed XML also contained a lifecycle exception in output.
The Lead captured accepted brush state, rejected mismatched paint and moved all UI callbacks
under a window/document-owned scheduler with disable/close cancellation. Rapid input and
close/document-replacement regressions passed; the combined gate above now also requires no
lifecycle/GUI/unhandled exceptions in XML output or the Editor log. Both artifacts are clean.
C# diagnostics, scope and existing metadata checks passed.
The next review identified premature pointer selection before delayed-field commit and
keyboard Delete/undo overtaking queued clicks. Selection now waits for the original inspector
commit; pointer, keyboard mutations and undo/redo share accepted-input ordering. A separate
accepted target survives the selection side effect of an entity-property commit. Real event
regressions cover pending X edit -> empty cell click -> Delete and paint -> Delete/undo without
an intervening queue drain. The final combined gate above and clean XML/log cover these fixes.
No human usability verdict, Play Mode, assignment/publication, player-save or current Radio
Tower change is claimed. The final configured Reviewer invocation failed with
`TypeError: terminated` (client request `a0a2e73d-1119-4b86-9b4c-8b3c734f45ea`), reporting an
ongoing GitHub service disruption. No further retry or provider switch was made. The Lead
completed explicit self-review of the final input-order changes, owner-bound callbacks, prior
material findings and the clean 200/200 evidence. No unresolved material finding or required
check was waived; no independent PASS is claimed for the final candidate. M6.8b/M6.8 are
accepted under that documented fallback. M6.9 does not start as part of this task.

---

## `M6.9` - Isolated board test-play and authoring acceptance

**Status:** `Active` - M6.9a is Done; the owner accepted M6.9e's delivered authoring usability on 2026-11-19, recorded on 2026-11-20. M6.9e consolidates the remaining M6.9b corrections and M6.9c/d delivery scope. Its bounded two-test correction passed independent review; no repeat owner acceptance or complete historical test rerun is claimed.
**Priority:** P2 after M6.8, before bulk map authoring if adopted.
**Related contract:** M6.7 publishing/isolation boundary, the [2026-11-16 segment-authoring amendment](GameDesignContract.md#segment-scoped-authoring---accepted-amendment-2026-11-16), the [2026-11-18 unified-authoring amendment](GameDesignContract.md#unified-board-authoring---accepted-amendment-2026-11-18), normal command/intent rules and existing solver contracts.
**Rationale:** Authors need to try real commands, costs and enemies without replacing a campaign or risking real profile data.
**Current behavior:** M6.9a/b/e provide isolated exact-snapshot launch/recovery, shared single-exit authoring, production generation into editable drafts and explicit sandbox segment assignments. Player storage and campaign publications remain protected; final usability is not inferred from technical checks.
**Expected outcome:** The owner can build, validate, test, revise and reopen a supported ordinary or landmark board and decide whether this tool is worth adopting.
**Scope:** M6.9a supplies the Editor-only bootstrap/sandbox boundary; M6.9b adds snapshot launch, safe return and bounded solver integration. Owner-approved M6.9e consolidates the shared-format, painting/generation and targeted sandbox-assignment correction previously split across M6.9c/d and part of M6.10. Real runtime, one Editor and external temporary storage only; production publication remains outside this delivery.
**Non-goals:** A second resolver/AI, general solvability claims, automatic campaign publication, real player-data writes, remote sharing/telemetry, pinned-content rewrites or changes to current Radio Tower content.
**Allowed file area:** Only the closed stages below, their Unity-generated new metadata, authoring documents and the exact GUID-preserving source asset renames listed in M6.9e. No scene/Resources/production-template changes or real storage access.
**Save and compatibility impact:** Existing run v5/profile v2 DTOs remain unchanged in isolated storage; no migration/reset or change to normal launch defaults. Shared template/assignment schema 2 is separate from strict legacy schema 1 and player saves. Missing isolation refuses launch before stores or gameplay objects exist.
**Delivery ownership:** The Lead implements, diagnoses and runs technical checks; the Reviewer is read-only under AGENTS.md. The owner performs the final practical exercise and records Accept/Revise/Defer. Human usability is not a handoff of unfinished implementation or debugging.

**Planning baseline (2026-11-16):** Git root `D:/Repos/HallowBlaze`, source branch
`M6/8b/VisualBoardAuthoringWindow`, HEAD `8be2b06f245a0d7e0dc386a1824469c6c4f6f43d`.
The owner requested a new branch; `Docs/SegmentBoardAuthoringVision` starts there. The only
pre-existing change is the documented Standalone `SENTIS_ANALYTICS_ENABLED` removal and stays
untouched. Closed writes for this documentation task are Git-root-relative
`HallowBlaze/Docs/GameDesignContract.md`, `HallowBlaze/Docs/BoardGeneration.md` and
`HallowBlaze/Docs/TechnicalRoadmap.md`. No code stage, commit or push is authorized here.

**Direction closeout (2026-11-16):** The segment-scoped authoring/biome amendment is accepted
as documentation only. Markdown structure, 114 local links, 34 heading links, cross-document
requirements, whitespace and baseline/scope checks passed; independent read-only Reviewer
returned PASS with no material findings. M6.9a remains the next implementation stage; this
amendment does not complete M6.9c's source-grounded format/compatibility contract, activate any
code card or claim a Unity/test-play/usability result. No code/assets, commit or push changed.

### M6.9a - Explicit isolated-launch prerequisite

**Status:** `Done` - implemented, validated and independently reviewed on 2026-11-16.
**Baseline:** Git root `D:/Repos/HallowBlaze`, branch `M6/9/IsolatedBoardTestPlay`,
HEAD `d753210a1803f131f926206f98c115fddcd68f18`; worktree clean. The owner authorized the
new branch and M6.9 implementation, not a commit or push. Closed writes are exactly the
M6.9a paths below, their Unity-generated new metadata and `Docs/BoardGeneration.md` /
`Docs/TechnicalRoadmap.md`. Later children require their own accepted prerequisites.

**Owner-approved scope correction (2026-11-16):** The local-world graphics test exposed the
atlas's separate production-world loader. The owner explicitly approved minimal sandbox
integration in `Assets/Scripts/Presentation/Atlas/AtlasScreenController.cs`, with regressions
in the existing isolation fixture; normal atlas behavior/appearance remains unchanged.

**Dependencies:** M6.8a/b passed/reviewed. **Closed writes:**
`Assets/Scripts/Presentation/Runtime/BoardAuthoringTestContext.cs` (Editor-conditional context);
`Assets/Scripts/GameManager.cs` (consume/clear context before stores/world/bootstrap and
sandbox/suppress high-score persistence); `Assets/Scripts/SoundManager.cs` (sandbox/suppress
audio-preference writes while the authoring context is active); `Assets/Scripts/BoardManager.cs`
(compose the supplied validated landmark snapshot with existing views/tool allocation);
`Assets/Scripts/Presentation/Atlas/AtlasScreenController.cs` (consume the same sandbox world/root;
no normal atlas or presentation changes);
`Assets/Tests/PlayMode/BoardAuthoringIsolationTests.cs`; the two authoring documents.
No new gameplay branch in resolver/AI, reflection-based launcher or assembly/package change.
The supplied snapshot does not alter the production Radio Tower random-variant policy.

**Acceptance:** Explicit world/address/template/variant input and unique external save root;
real blueprint composition with pressure bindings before intents; no ordinary fallback for a
bad authored snapshot; no real profile/run/PlayerPrefs writes. Context is Editor-only,
single-owner and revoked on sandbox end/error/unexpected reload. Controlled travel scene
reloads retain the isolated root and immutable world/publication context, rechecked before the
next bootstrap; only the previous board runtime is released. Normal launch without context is unchanged.

**Required checks:** Graphics PlayMode `BoardAuthoringIsolationTests`: invalid/no-root launch
refused before I/O; exact snapshot/state/view/initial-intent parity; accepted/rejected command
costs, push/gate/tool/food effects and terminal outcomes through actual runtime; isolated profile,
run, Continue and high score; compose/save failure and allocator rollback; exit/death/stop/reload
termination cleanup followed by a normal-launch default check; expected Play Mode entry-domain
reload restores the pending launch before bootstrap. A controlled gameplay-scene reload retains
the same isolated root/context across real bootstrap, with no stale outgoing-scene revocation.
Use injected sentinels/fake roots, never the
real player's directory. Check Player builds exclude the context and Editor-only API references.

**Closeout:** Graphics PlayMode passed 16/16 isolation cases after the final protected-root fix;
the previous combined gate passed 56/56 (15 isolation + 41 existing bootstrap cases). Actual
Player script compilation passed with the Editor context absent. Independent review identified
post-cancellation menu storage, cold-start audio, error cleanup and protected-TEMP gaps; all were
corrected with regressions and the final candidate received PASS. The owner separately approved
regeneration of corrupt project package cache and three UPM state files, with external backups;
manifest, package lock and Unity version remained unchanged. The corruption's original cause is
unknown. M6.9b owns the launcher/recovery UI and practical owner acceptance; neither is claimed here.

### M6.9b - Test action, recovery and solver results

**Status:** `Active` - the original single-exit gap was superseded by M6.9e. The owner confirmed the delivered editor's usability on 2026-11-19; the two automated input tests in its 2026-11-20 continuation now pass after correcting their synchronization. Earlier evidence below describes its dated candidate, not a new request for owner acceptance.
**Dependencies:** M6.9a passed/reviewed. **Closed writes:**
`Assets/Editor/BoardAuthoring/BoardTestPlayLauncher.cs`, `BoardDraftRecovery.cs`,
`BoardSolverAdapter.cs`, `BoardAuthoringWindow.cs`; M6.8a document adapter only for recovery;
`Assets/Tests/EditMode/BoardAuthoringTestPlayTests.cs`,
`Assets/Tests/PlayMode/BoardAuthoringIsolationTests.cs`; the two authoring documents.
The owner approved adding only references to the existing Core.Session, Turns.Contracts and
Turns.Resolution assemblies in `Assets/Editor/BoardAuthoring/HallowBlaze.Editor.BoardAuthoring.asmdef`
to integrate the existing solver without copying runtime rules or adding packages.
The delegated continuation on 2026-11-18 also includes only the recovery-wait timeout in
`Assets/Tests/EditMode/BoardAuthoringWindowTests.cs`: a bounded 10-second deadline replaces 30
runner iterations; all existing recovery assertions remain unchanged.
The owner's subsequent UI feedback additionally scopes inspector viewport sizing in
`Assets/Editor/BoardAuthoring/BoardPropertyPanel.cs`, centered layout in the existing window,
and geometry assertions/captures in the existing window tests. Runtime/schema guards are unchanged.

**Acceptance:** Immutable validated snapshot; visible seed/variant/resources/equipment; Stop /
Cancel for existing Play Mode; preserve dirty draft, selection and undo across domain reload;
restore prior scene setup without saving sandbox mutations. Resolve pre-existing dirty scenes
explicitly or cancel. Reset/retest touches only the sandbox. The owner completes create ->
paint -> save -> local test -> revise -> reopen and records Accept/Revise/Defer; this is tool
usability acceptance, not board balance, publication or a new M6.6 human gate.

**Required checks:** Focused EditMode `BoardAuthoringTestPlayTests` and the PlayMode isolation
fixture cover snapshot immutability, failed launch, stop/reload/recovery, repeat launch and no
project writes. Solver tests assert existing supported rules and exact `Solved`, exhausted
`NoSolution`, state/depth/time-limit and invalid/unsupported handling; a found path is executed
on independent real owners with requested outcome assertions. Use unchanged 50k/32/10s defaults;
do not add Listener/shovel/cache/pit simulation, command export or portable replay. Actual local
authoring exercise is required before M6.9b acceptance, not claimed by automated tests. The M6.9
umbrella is Done only after M6.9c/d and their ordinary-board exercise also pass.

**Technical candidate (2026-11-18):** Test/Stop, explicit variant/seed/Health/Food/axe inputs,
immutable snapshot, Editor scene/start-scene restoration and full document/selection/undo recovery
are implemented. Existing Play Mode requires explicit Stop/Cancel and a later Test; unresolved dirty
scenes are never discarded. Separate solver results retain existing bounds and execute found paths
on fresh production-rule owners, checking the requested outcome. Graphics EditMode authoring gate
94/94 and graphics PlayMode isolation gate 16/16 passed; actual Edit/Play/Edit restores Menu+Main,
the active scene and previous Play Mode start scene. Initial review findings are corrected with
regressions: pending/failed entry recovery preserves later dirty scenes until explicit save/cancel,
and an unavailable draft folder cannot block memory/history recovery or independent start-scene cleanup.
The follow-up unnamed additive-scene finding is also corrected: direct SceneManager checks refuse
even an empty unnamed additive scene before context/recovery publication, preserving the full setup.
No scenes, published content, project settings or packages changed.
Independent re-review PASS on 2026-11-18 confirmed all three findings closed with no new material
defects. The owner usability decision is still pending; no ordinary-format implementation
or M6.9b/M6.9 umbrella completion is claimed.

**Owner exercise in progress (2026-11-18):** The owner cannot test a newly painted floor/player/
single-exit board: the existing landmark reader requires at least two named outcomes and a mandatory
goal. This is an unresolved authoring-format/workflow gap, not a failed simulation of the board.
Palette enablement, generator-to-draft workflow and a common board-authoring model were also raised;
they are not delivered by the current landmark implementation or silently approved by this note.
Do not invent a second outcome to complete the exercise or claim owner acceptance.
The reported short inspector and left-aligned wide workspace have a local UI correction: viewport
height follows the canvas; the bounded working group is centered, with stacking retained for narrow
windows. Live Pipeline window tests passed 21/21, with geometry/captures at 640/1280/1600 GUI-point
widths and the owner's unsaved draft/history preserved. Independent UI re-review PASS on 2026-11-18
covers this layout correction only; the single-exit issue and final owner acceptance remain open.

### M6.9e - Unified board authoring and targeted sandbox assignments

**Status:** `Active` - owner usability accepted on 2026-11-19, recorded on 2026-11-20. The two bounded input-test corrections and independent review passed; this is not a claim that every historical check was rerun. Explicitly approved by the owner on 2026-11-18 after the first editor exercise.
This is one corrective delivery task, not an acceptance of the incomplete M6.9b workflow. It
consolidates the pending M6.9c/d contract and implementation plus the assignment workflow needed
for the next exercise; those earlier dependency gates do not require accepting the broken workflow.
The existing branch and identified M6.9a/b/UI changes remain the authorized working baseline:
`M6/9/IsolatedBoardTestPlay`, HEAD `d753210a1803f131f926206f98c115fddcd68f18`, Git root
`D:/Repos/HallowBlaze`. No commit, push or new branch is authorized by this task.

**Accepted behavior:** One board document and Editor workflow, independent of a place's landmark
role. One player start, at least one executable exit and a realizable exit path are sufficient;
generator balance/perimeter targets must not reject a manually authored open board. Multiple named
outcomes remain supported but are not mandatory. Every supported palette brush paints immediately,
atomically maintaining content/binding metadata and undo. Generate uses the actual production
pipeline, explicit preset/context and reproducible seed; its accepted blueprint becomes a detached
editable snapshot. Regenerate cannot silently replace unsaved edits. Save/reopen/Test preserve the
exact edited snapshot. An explicit assignment selects a versioned template/variant for one existing
route segment, including a landmark destination's final segment; assignment is not a route-wide pool.
Intermediate exits advance a segment, final exits perform normal arrival/day completion. Initial
activation and travel testing remain isolated; published campaign content and player saves stay intact.
Rename misleading owned assets/prefabs at their source with Unity-preserved GUIDs and references;
do not add a display-name translation/alias dictionary. Stable persisted textual content IDs remain
compatible; changing an asset name is not permission to rewrite published/save identifiers.

**Implementation decisions:** Add versioned shared board data while retaining strict schema-1
landmark readers and Radio Tower behavior. Reuse the real blueprint/state/resolver, generation
pipeline, interaction rules and bounded solver; no second game engine. Distinguish malformed data,
unreachable goals and incomplete bounded checks. A budget limit is never a proof of no solution.
Shared exits do not require a mandatory flag; any executable exit may prove playability, and
unrelated painting preserves the author's optional flags.
Draft recovery accepts unfinished work; executable snapshots and assignments require validated data.
Generator constraints remain enforced on generated candidates, not retroactively on hand edits.

**Closed source writes:** Existing M6.9a/b paths; `Assets/Editor/BoardAuthoring/BoardGridView.cs`,
`BoardTemplateDocument.cs`, `BoardAuthoringJson.cs`, `BoardAuthoringValidation.cs`, `BoardDocumentStore.cs`,
`BoardPropertyPanel.cs`; new `Assets/Editor/BoardAuthoring/BoardGenerationAdapter.cs` and
`BoardAssignmentPanel.cs`; new `Assets/Scripts/Core/Generation/BoardTemplate.cs`, `BoardTemplateJson.cs`,
`BoardAssignment.cs`; existing `Assets/Scripts/Core/Generation/Landmarks/LandmarkTemplateJson.cs`,
`LandmarkSolver.cs`, `LandmarkTemplate.cs`; `Assets/Scripts/Presentation/Runtime/BlueprintBoardRuntimeComposer.cs`,
`OrdinaryBoardContent.cs`; existing `Assets/Tests/EditMode/BoardAuthoringDocumentTests.cs`,
`BoardAuthoringWindowTests.cs`, `BoardAuthoringTestPlayTests.cs`; new
`Assets/Tests/EditMode/UnifiedBoardAuthoringTests.cs`; existing
`Assets/Tests/PlayMode/BoardAuthoringIsolationTests.cs`,
`Assets/Tests/PlayMode/HallowBlaze.Tests.PlayMode.asmdef` (explicit reference to the already installed
Newtonsoft.Json for structured shared fixtures, no package/version change); `Docs/GameDesignContract.md`,
`Docs/BoardGeneration.md`, this roadmap, and Unity-generated metadata for new assets. Exact asset
rename source/destination pairs must be recorded before Unity asset moves. No broad asset-directory,
package, project-settings, scene-content or player-save-schema write grant is implied.

**Acceptance gates:** Focused shared-data/document/palette/generation/assignment EditMode tests;
real isolated PlayMode start, rejected/accepted commands and one-exit completion; intermediate and
landmark-target assignment identity/arrival behavior; generation determinism and snapshot parity;
existing schema-1 lossless round trips and Radio Tower tests; no player-data/project-publication writes;
asset GUID/reference integrity; native wide/narrow UI smoke; independent review after validation.
Do not ask the owner to repeat the exercise until all technical gates pass. Final owner usability
acceptance is still required and must not be inferred from automation.

**Exact naming scope (recorded before moves):** `Assets/Prefabs/Tiles/Wall1.prefab` through
`Wall8.prefab` -> `Bush01.prefab` through `Bush08.prefab`; `Assets/Prefabs/Enemy1.prefab` ->
`Shambler10.prefab`, `Enemy2.prefab` -> `Shambler20.prefab`;
`Assets/Prefabs/Tiles/Food2.prefab` -> `Berries.prefab`;
`Assets/Prefabs/Tiles/LandmarkAxe.prefab` -> `Axe.prefab`;
`Assets/Sprites/LandmarkAxe.png` -> `Axe.png`. Unity moves their existing metadata, not new GUIDs.
Also allow the dedicated Editor operation `Assets/Editor/BoardAuthoring/BoardContentAssetMaintenance.cs`
and its generated metadata, and path-only updates in `Assets/Tests/EditMode/RadioTowerLandmarkTests.cs`
and `Assets/Tests/PlayMode/{AxePresentationTests,BoardRuntimeStartupTests,NoiseGateCaptureTests,
OrderedBoardPresentationTests,ShovelPresentationTests}.cs`. These are references to renamed assets,
not test/gameplay behavior changes. Accurate existing Floor, Exit, Boulder, Gate, PressurePlate,
Food, Soda, Carrot and AidKit names remain unchanged; third-party sprite-sheet subassets are untouched.

**Technical readiness (2026-11-19):** Focused EditMode 321/321 and graphics PlayMode 111/111 passed;
actual Player scripts compiled with the Editor context absent. Native 640/1280/1600 window checks,
exact snapshot recovery, assigned intermediate/final travel, asset metadata/GUIDs and scope checks
passed. Independent re-review PASS closed both findings: shared all-optional exits and legacy berry
preview/runtime parity. The owner-authorized exact stash recovery restored the reviewed tracked
patch and preserved every untracked file; the stash remains retained, with no commit or push.
Implementation is ready for the owner's repeat create/generate -> paint -> assign -> save -> Test
-> Stop -> revise -> reopen exercise; this is not a recorded usability acceptance.

**Owner fruit/Test correction (2026-11-19, technically validated):** Use Blueberries +10 Food and
Raspberries +5 Food for every current and retained content ID, including Radio Tower and
reconstruction after Continue; do not change accumulated Food, save schemas, IDs, seeds or layout.
Exact additional source moves are `Assets/Prefabs/Tiles/Berries.prefab` -> `Blueberries.prefab`
and `Assets/Prefabs/Tiles/Food.prefab` -> `Raspberries.prefab`, with their original metadata/GUIDs.
Also allow reward edits in `LegacyBoardLayout.cs`, `OrdinaryBoardContent.cs`, `RadioTowerLandmark.cs`,
palette and maintenance updates, path-only fixes in `ToolPickupPresentationTests.cs`, focused
fruit/launcher tests, `BoardTestPlayLauncher.cs` and these authoring/contract documents. Test must
allow one clean unnamed scene with its camera, without weakening dirty/additive scene protection.
Earlier readiness evidence precedes this correction and the pending palette/library feedback;
neither is a completed owner usability acceptance.

Focused checks for this correction passed: 18 shared-authoring cases, 23 Radio Tower cases,
four real fruit collection cases, two production food/HUD cases and both unnamed-camera
launcher cases, including actual Edit -> Play -> Edit. Independent read-only review returned
PASS. Two additional-scene cases were not executed because Unity requires a saved base scene;
they are explicitly skipped, not counted as passed. The owner's document, selected variant,
undo/redo and clean camera scene were preserved. These results do not close the earlier narrow
workspace-scroll failure or the unfinished named-library acceptance. No commit or push was made.

**Owner Check/Play UI correction (2026-11-19, technically validated):** The owner approved a
separate `Check board` action with visible playability evidence and `Play selected variant` for
the isolated manual test. Reuse the existing solver and launcher guards without changing rules,
budgets, schemas, saves, assignments or scenes. A check must not launch Play Mode or change
draft/history, and its result must become stale when the board, variant, seed, starting Health,
Food or axe changes. Preserve distinct invalid, no-solution and incomplete-limit results.
Normal live-window validation exposed undelivered `delayCall` actions, so the same guarded
window queue now uses one-shot `EditorApplication.update` callbacks with teardown cancellation;
native click tests must pass without manually executing those callbacks.
Closed writes: `Assets/Editor/BoardAuthoring/BoardAuthoringWindow.cs`, its existing
`Assets/Tests/EditMode/BoardAuthoringWindowTests.cs`, optional neighboring shared-authoring tests,
and this card plus `Docs/BoardGeneration.md`. Prior palette/library work remains a preserved
baseline, not an additional acceptance claim for this correction.

Focused validation passed 15 cases: 11 Check/Play and result-lifetime cases, the existing
pending-action close/replace test, and three distinct solver-limit cases. The native command
test covered 640/1280 windows with automatic callback execution and a fresh guarded Play refusal
for each click. A separate live-window click outside the test runner verified and replayed an
exit, preserving the complete initialized draft/window recovery snapshot without entering Play
Mode or creating recovery state. Unity compilation, closed-scope integrity and local links passed.
Independent read-only review returned PASS; its nonblocking test-assertion gap was corrected and
the strengthened native test passed. No gameplay, scene, asset, package or save changes were made.
The earlier workspace-scroll failure and named-library acceptance remain open; no commit or push
was made.

**Owner usability acceptance (2026-11-19, recorded 2026-11-20):** The owner confirmed that the
delivered editor works well and explicitly clarified that the positive feedback meant the
owner's tests had passed. This accepts the current authoring experience, including the separate
Check/Play workflow; it is owner-reported evidence, not an agent-run human test or a verdict on
board balance, campaign publication or multi-board travel. No repeat owner exercise is requested
to establish the same acceptance.

**Bounded technical follow-up (authorized 2026-11-20):** Independently of that acceptance,
`PendingPointerDeleteAndUndoKeepInputOrder` and `PendingPointerKeepsAcceptedBrushAndLayer` in
`Assets/Tests/EditMode/BoardAuthoringWindowTests.cs` were failing. Limit diagnosis to those two tests
and their immediate window/grid input owners, with focused reruns and independent review of any
correction. Preserve earlier validated behavior and all existing user-owned changes. The owner
also approved defining the remaining M6.10 scope before implementing isolated generated ->
authored middle -> authored final travel; this does not authorize production publication or save
format changes.

**Bounded follow-up result (2026-11-20):** Both tests passed, 2/2 with zero failures or skips,
in a fresh graphics-enabled Unity batch run. Diagnostic assertions proved that the window accepted
the pointer/key actions in order. A temporary execution probe then showed that the tests' unrelated
`delayCall` marker could complete before the production window's `update` actions. The tests now
wait for their own window's pending-action set to become empty and explicitly assert completion;
all document, undo, layer and command-order assertions remain. No callbacks are executed manually.
The probe was removed and production code is unchanged from this continuation's baseline. This
resolves those two test failures without claiming that all previous UI checks were freshly rerun.
Independent read-only review returned PASS after the contradictory current parent-status wording
was corrected; no further Unity tests were required for that documentation-only correction.

### M6.9c - Ordinary-board data and compatibility contract

**Status:** `Planned` - original split delivery is consolidated into owner-approved M6.9e; retained as historical scope, not a second prerequisite blocking that correction.
**Priority:** P2; required before ordinary authoring and the amended M6.10 can become Ready.
**Related contract:** Accepted segment-scoped authoring and biome hierarchy; existing blueprint,
validation, landmark and saved-address boundaries.
**Rationale:** The current landmark schema requires multiple outcomes and final placement; ordinary
single-exit boards must not be disguised as landmarks or require a second rules engine.
**Current behavior:** Delivered M6.8 edits only the strict landmark schema-1/catalog subset.
**Expected outcome:** A source-grounded ordinary template/assignment contract with exact closed
implementation paths, validation rules and a compatibility decision.
**Scope:** Define board kind/exit semantics, structured encoding and lossless reader/writer behavior,
versioned template/variant identity, prototype catalog and future biome resolution, exact segment
configuration lookup and Editor recovery. Decide whether existing encoding can be reused or needs
an explicit versioned extension. Specify ordinary publication before selection, active/unvisited
segment Continue, and any required run-format migration without using `ActiveLandmark` for ordinary
boards. Freeze the exact M6.9d/M6.10 source/test allowlists and reject any remaining Open decision
before Ready.
**Non-goals:** Code, new mechanics/palette entries/biome assets, route pools, landmark guard changes,
production publication or changes to accepted M6.8 evidence.
**Dependencies:** Accepted 2026-11-16 direction and M6.8; implementation order remains M6.9a/b ->
M6.9c -> M6.9d. No M8.2 implementation dependency: the prototype catalog must remain explicit.
**Closed writes:** Only `Docs/GameDesignContract.md`, `Docs/BoardGeneration.md` and the affected
cards/queue in `Docs/TechnicalRoadmap.md`. Runtime/schema/assets remain read-only.
**Acceptance:** Complete ordinary/landmark compatibility and supported-placement matrices;
single-exit authoring without fake outcomes; source-grounded format/version decision; closed
implementation scopes; no silent migration, published-key mutation or weakening of landmark APIs.
**Required checks:** Existing reader/writer/blueprint/travel/source walkthrough, schema examples
and round-trip test specifications, Markdown links/structure, cross-document consistency and
scope checks. This is documentation-only; future runtime results are not acceptance evidence here.
**Save impact:** A decision/specification only. If new persistent fields are necessary, define
versioning, migration/rejection and isolated test cases before code; never reset real player data.
**Required evidence:** Format/field/version matrix, ordinary vs landmark exit flow, resolved-catalog
policy and exact executable child scopes. The current vision amendment does not close this card.

### M6.9d - Ordinary-board authoring and isolated local test

**Status:** `Planned` - original split delivery is consolidated into owner-approved M6.9e; no separate implementation should duplicate the shared-board correction.
**Priority:** P2 after M6.9b/c, before amended M6.10.
**Related contract:** M6.9c's accepted ordinary format and the unchanged isolation/runtime rules.
**Rationale:** Segment assignments need a genuinely ordinary board path, not a forced landmark.
**Current behavior:** Existing document/window and planned M6.9a/b are landmark-oriented.
**Expected outcome:** Create, paint, validate, save, reopen and locally play an ordinary single-exit
board using the same Editor workflow and real runtime.
**Scope:** Implement only the accepted ordinary data/codec/composition adapters; extend document,
window, palette resolution, recovery and snapshot tests while preserving existing landmark files.
Do not introduce another resolver or duplicate the authoritative board/link validators.
**Non-goals:** Assignment/publication UI, biome production, new terrain rules, expanded solver
simulation, arbitrary scripts, route topology edits or campaign activation.
**Dependencies:** M6.9a/b and M6.9c accepted.
**Allowed file area:** No runtime write grant exists yet. M6.9c must list exact ordinary model/
reader/writer/adapter paths, necessary existing document/window/context/bootstrap integrations,
EditMode/PlayMode test files, Unity-generated metadata and the two authoring documents before
this card becomes Ready. Directory-wide or wildcard runtime permissions are not acceptable.
**Acceptance:** Ordinary single-exit data stays distinct from landmark outcomes; all supported
variants round-trip losslessly; invalid/unknown input is refused without destructive conversion;
painting/undo/recovery survive local test; explicit prototype catalog is respected; existing
Radio Tower and ordinary/legacy publications remain unchanged.
**Required checks:** Focused ordinary codec/document/window EditMode checks; graphics PlayMode
isolation with real accepted/rejected commands, pressure/tool/food behavior and terminal exit;
snapshot parity and no project/player-data writes. Existing landmark fixtures stay green.
Unsupported solver board kinds/rules are reported explicitly, not treated as NoSolution or
silently modeled as landmarks. Owner performs create -> paint -> save -> local test -> revise ->
reopen on an ordinary draft and records Accept/Revise/Defer.
**Save impact:** Exactly the M6.9c decision, with isolated compatibility checks; no implicit schema
bump, reset or ordinary selection stored in landmark state.
**Required evidence:** Actual focused results, read-only asset/scope checks and the dated owner
exercise. Technical completion belongs to the Lead; usability acceptance belongs to the owner.

---

## `M6.10` - Board-template assignments to existing route segments

**Status:** `Done` - the limited route-sandbox increment and M6.10a/b/c are complete within their delivered editor/sandbox scope. M6.10b received owner usability acceptance on 2026-11-24; M6.10c received technical verification, independent re-review PASS and owner acceptance on 2026-11-25. Production campaign activation, measured balance and the separate Check board TimeLimit are not claimed.
**Priority:** P2 with the initial editor, before bulk handcrafted route content.
**Related contract:** Section 27.2 segment-authoring amendment, section 15 biome hierarchy and existing route, template and pinned-selection contracts.
**Rationale:** A local board and its place in a journey are different data. Explicit placements let an author reuse a template and control which board appears along a route without copying grids or editing campaign JSON by hand.
**Current behavior:** The M6.9e shared-board workflow and limited increment below support exact saved assignments in an isolated single-board or one-route test. Production `DeserializePlacement` remains final-landmark-only; no production ordinary publication/archive loader is supplied here. Existing Radio Tower unpinned selections use M6.6 RNG and remain unchanged.
**Expected outcome:** A segment uses the existing generator, a fixed exact board, or an explicitly authored pool whose equally likely template/version/variant entries resolve to one retained choice per journey. The editor supports isolated travel and quickly compares resource supply on a board, within a pool and across a route.
**Scope:** M6.10a defines versioned pool publications, deterministic selection and durable compatibility; M6.10b implements explicit pool editing/preview and sandbox travel; M6.10c adds the resource-balance side panel. Reuse the delivered shared-board library and route sandbox. Pools belong to stable segments, not whole routes/biomes; topology and rules remain unchanged.
**Non-goals:** Graph creation/reordering, route-wide/biome-wide pools, weights, adaptive odds, no-repeat rules, new mechanics, Radio Tower changes, automatic balancing, production campaign activation or a second resolver. The reported Check board TimeLimit is a separate correction, not part of this documentation change.
**Dependencies:** The owner-approved M6.9e consolidation and completed route increment are the implementation baseline; do not reimplement historical M6.9c/d as duplicate prerequisites. M6.10a must freeze its pool/selection/DTO compatibility contract and exact paths before Ready, followed by M6.10b and M6.10c. Existing M7 and human-gate decisions are not reopened; use the prototype catalog until M8.2.
**Allowed file area:** This planning revision writes only `Docs/GameDesignContract.md`, `Docs/BoardGeneration.md` and this roadmap. Future cards require exact source/test allowlists before implementation. No runtime, asset, scene, package, project setting, saved map or player-data writes are granted by the plan.
**Save and compatibility impact:** Preserve existing fixed assignments, full saved addresses, old generator-backed legs and legacy landmark records. New pool choices require a separately reviewed versioned DTO/selection and old-save migration/refusal contract before code; ordinary choices never use `ActiveLandmark`. No reset, silent reroll or production publication is authorized.

**Planning amendment (2026-11-22):** The owner explicitly approved equal chances per distinct
template/version/variant entry and seed-dependent choices retained for a started journey, then
requested fast resource totals for each pool and route. The owning rules are in
[the accepted pool/resource amendment](GameDesignContract.md#segment-map-pools-and-resource-balance---accepted-amendment-2026-11-22).
The existing dirty worktree, including the owner's `AGENTS.md` change, is authorized baseline
and remains outside this three-document write scope. This is a plan, not pool implementation.

**Planning result (2026-11-22):** `Done` - the three-document revision received independent
Reviewer PASS. M6.10a/b/c remain Planned; no pool, resource panel or Check board fix is delivered.

### M6.10 Increment - One Immutable Route Sandbox

**Status:** `Done` - technical delivery accepted on 2026-11-20 after focused validation and
independent Reviewer PASS. The owner separately reported successful three-map travel on 2026-11-22;
that result does not establish pool behavior or balance. Broader M6.10a/b/c work remains Planned.
This uses the accepted M6.9e shared-board workflow instead of reimplementing its painting,
saved-board library or single-segment assignment UI.

**Closed writes:** `Assets/Scripts/Presentation/Runtime/BoardAuthoringTestContext.cs`,
`Assets/Editor/BoardAuthoring/BoardAuthoringWindow.cs`,
`Assets/Editor/BoardAuthoring/BoardTestPlayLauncher.cs`,
`Assets/Tests/PlayMode/BoardAuthoringIsolationTests.cs`,
`Assets/Tests/EditMode/BoardAuthoringTestPlayTests.cs`,
`Assets/Tests/EditMode/BoardAuthoringWindowTests.cs`, this roadmap and `Docs/BoardGeneration.md`.
Reuse existing files/assemblies; no new asset, GUID, package, scene or player-save schema is needed.

**Contract:** Add an explicit `Play route` command beside the existing Check/Play actions. It
requires a clean saved board and selected route assignment. Capture the saved shared-board
templates and exact assignments for that route from the chosen external library, show their
ordered segment/template/version/variant preview, and require Start/Cancel. Cancellation leaves
the document, scenes and context untouched. Preflight the full captured set before reserving a
new sandbox root: reject missing/invalid content, duplicate segment assignments, mismatched
world/configuration/variant/route identity and conflicting payloads with the same template/version.
The captured world and contents remain immutable through gameplay scene reloads; later library
edits cannot change an active test, and a second activation cannot replace it.

Start at the existing route's first segment with explicit seed/resources/equipment. Unassigned
ordinary segments use their unchanged deterministic generator; mapped segments use the exact
captured shared snapshots with distinct real addresses and fresh board-local state. Retain the
existing single-segment and strict legacy Radio Tower paths. An unassigned segment whose existing
configuration is not supported by this ordinary route-sandbox increment must be refused during
preflight, never silently converted or rerolled. Intermediate exits advance only one segment;
the final exit commits normal arrival/day exactly once, revokes the one-route context and returns
through launcher recovery. Stop restores the existing editor draft and scene setup through that
same boundary. The retained diagnostic root never reactivates the sandbox or grants player-store
access.

**Required checks:** Focused preflight/refusal and recovery checks using disposable external
data; actual generated entry -> authored middle -> authored final travel across real gameplay
reloads with one root/world and exact content; unchanged day until final arrival, resources and
rejected-command costs, distinct board addresses and mutable state, no legacy landmark record for
shared boards. Preserve existing assigned intermediate/final and controlled-reload regressions.
Review only after these checks pass. This increment does not supply a production publication
index, archived-version migration, persistent post-Stop sandbox Continue, route editing, random
template pools or the remaining broad M6.10a/b acceptance criteria.

**Implementation (2026-11-20):** `Play route` sits beside Check/Play and is available for a clean
saved board with an exact saved assignment. Its Start/Cancel preview includes every ordered
segment, generated configuration or captured template/version/variant, and explicit starting
inputs. Captured strings, not reread files, feed the shared launcher and Editor-only runtime.
Invalid/missing publications, conflicting copies, duplicate assignment files, external source
drift and a changed draft/target during preview refuse activation. Identical saved copies of one
template are not mistaken for multiple assignments. The explicit route identity survives Play
Mode serialization without redirecting existing local/assigned tests into the route branch.

**Focused validation (2026-11-20):** EditMode 20/20 and PlayMode 15/15 passed with no skipped
tests. These cover native 640/1280 action geometry, preview/cancel/refusals, real domain-reload
recovery, generated entry -> distinct captured middle/final gameplay reloads, exact movement
costs, day/arrival boundaries and existing shared/strict-legacy paths. Actual Player compilation
passed with the authoring context absent. These are the focused increment gates, not a new claim
that every historical editor suite or owner exercise was repeated.

**Independent review (2026-11-20):** PASS, with no material findings. Final-arrival context
revocation and editor restoration are covered by separate automated checks, not one combined
final-exit -> automatic Play exit -> editor-recovery test; this is a non-blocking coverage limit.

**Owner travel acceptance (2026-11-22):** The owner made the first three maps and reported that
Play route worked well. Preserve the separate unresolved seed-7/Shambler10 Check board TimeLimit
report; no automated rerun, solver correction or pool implementation is inferred from this result.

**Subsequent stage (2026-11-22):** M6.10a is now technically Done under the separate contract below.
The Planned references in the dated planning/increment results above describe those earlier
deliveries; they are not the current status of the new branch.

### M6.10a - Segment catalog/loader and publication prerequisite

**Status:** `Done` - technical foundation validated and independently reviewed on 2026-11-22.
Implementation was authorized by the owner after commit/push of the delivered editor and pool
plan, on `M6/10a/SegmentMapPools` from `b3e868b1287c655af3849660d2a57175908b54f5`.
No pool UI, resource panel, production activation or owner pooled-travel acceptance is claimed.
**Dependencies:** Delivered M6.9e shared authoring, the completed one-route sandbox and the
2026-11-22 contract amendment. Freeze exact runtime/persistence/test paths and the format,
algorithm, pinning transaction and old-save policy before Ready; owner approval is required for
any new product/reset/compatibility decision beyond the accepted amendment.
**Expected outcome:** One validated pool publication per composite world/version/segment key,
with exact shared template/version/variant entries, equal chances and immutable old versions.
Fixed assignments remain a supported source and absent bindings retain existing generation.

**Scope and acceptance:** Define a versioned pool identity/schema distinct from grid documents,
with stable segment/configuration and catalog compatibility. Duplicate entries, multiple pool
sources for one segment, empty configured pools, missing artifacts/variants and conflicting
versions fail full preflight, even if the offending entry is not selected. Do not reinterpret
old duplicate assignment files as membership or silently discard invalid candidates.

Specify a canonical-order, versioned equal-probability selection policy derived from run seed
and stable run/leg/traversal/segment/publication identity, independent of unrelated RNG streams.
Accepting a leg freezes its publication and persists every pooled segment choice atomically
before composition. A checkpoint failure cannot expose a partially selected usable leg; retry,
reload and Continue retain choices for active and unvisited segments. A later traversal may
choose again; no-repeat behavior is not promised. Pool edits affect future legs only.

Freeze a versioned durable representation of the exact choices and selected content provenance,
plus explicit handling of old fixed/generated active legs and legacy landmarks. Retain archived
maps/pools; missing old content refuses instead of rerolling or substituting. Ordinary selections
must not use `ActiveLandmark`; strict landmark guards, Radio Tower policy, segment addresses,
tool allocation and day/arrival semantics remain unchanged. Existing ephemeral Editor tests must
not silently acquire post-Stop resume; compatible retained-save fixtures are separate isolated
test roots. Production activation and player-data inspection remain out of scope.

**Planned integration boundary, not an executable allowlist:** Reuse current assignment readers,
shared template readers and authoring context. Freeze exact owning Core selection/state/DTO/
persistence paths, context/bootstrap integrations and focused tests before implementation. The
previous broad ordinary/landmark adapter plan is not permission to rewrite working M6.9e code.

**Implementation contract (2026-11-22):** Add a pure, immutable route publication containing
exact shared-board snapshots and fixed or pooled segment sources. Pool schema 1 entries carry
exact template/version/variant tuples; identities and their canonical content hashes are immutable.
Validate every entry before selecting. A dedicated PCG32 addressed stream uses canonical tuple
order and the run seed/run/leg/traversal/edge/segment/publication identity under selection policy
`hallowblaze.segment-pool.v1/1`; it never advances an existing run/generation/cosmetic stream.
Persist exact selections, pool/publication identities and content hashes in an immutable plan on
the active leg. `RouteTravelService.StartRoute` accepts an optional publication selector and
checkpoints the leg and whole plan together, rolling both back on failure. The default path
remains unchanged and never enables pools in production or the current Editor launcher.

Run JSON schema 6 adds a required nullable selection-plan field; profile remains schema 2.
Readers retain v1-v5 semantics and migrate them to no plan, never retroactively choosing content
for an already-started old leg. The plan survives intro/progress/Continue and clears on completion
or reset. Missing or changed archived publications/content fail exact resolution. Do not promise
mid-board persistence or extend the ephemeral Editor sandbox to post-Stop Continue.

**Closed writes (Git-root-relative):**
`HallowBlaze/Assets/Scripts/Core/Generation/BoardPoolPublication.cs`,
`HallowBlaze/Assets/Scripts/Core/State/RouteBoardPlan.cs`,
`HallowBlaze/Assets/Scripts/Core/State/ActiveRouteLegState.cs`,
`HallowBlaze/Assets/Scripts/Core/State/RunState.cs`,
`HallowBlaze/Assets/Scripts/Core/Persistence/Dto/RunStateV5Dto.cs`,
`HallowBlaze/Assets/Scripts/Core/Persistence/Dto/RunStateV6Dto.cs`,
`HallowBlaze/Assets/Scripts/Core/Persistence/Mapping/RunStateV5Mapper.cs`,
`HallowBlaze/Assets/Scripts/Core/Persistence/Mapping/RunStateV6Mapper.cs`,
`HallowBlaze/Assets/Scripts/Core/Persistence/PersistenceJsonSerializer.cs`,
`HallowBlaze/Assets/Scripts/Core/Session/RouteTravelService.cs`,
`HallowBlaze/Assets/Tests/EditMode/BoardPoolPublicationTests.cs`,
`HallowBlaze/Assets/Tests/EditMode/PersistenceDtoTests.cs`,
`HallowBlaze/Assets/Tests/EditMode/PersistenceStorageTests.cs`,
`HallowBlaze/Assets/Tests/EditMode/LandmarkProgressTests.cs`,
`HallowBlaze/Docs/GameDesignContract.md`, `HallowBlaze/Docs/BoardGeneration.md`, and this roadmap.
Only new source/test files receive Unity-generated metadata. Existing `.meta`, assemblies,
packages, settings, scenes, Editor UI/launcher, source map library and production assets remain
outside scope. The owner's existing `AGENTS.md` edit and exact SENTIS-token difference are
preserved baseline; parent `Boards/` is not inspected, staged or modified.
The two existing storage/landmark fixtures are scoped only to writer-version expectations and
removing the new field when constructing old-schema fixtures; their behavior assertions stay intact.

**Required checks:** Equal-probability index mapping and canonical order on fixed reproducible
inputs; zero/one/many entries; repeated seeds; changed file/UI ordering; unchanged unrelated RNG;
duplicate/missing/foreign/config/version/variant/catalog refusal; old fixed/generated/landmark
round-trip; new plan round-trip and corrupt/missing content; append-only publications; failed
leg checkpoint/retry with no new choices. In isolated tests, publish a newer pool after starting
a leg and prove Continue retains every active/unvisited choice, seed, address, resources, tools
and day. These are correctness tests, not a benchmark or permission to modify real player saves.

**Implementation (2026-11-22):** The pure reader creates detached schema-1 route publications,
canonical exact tuple ordering and content hashes. Its append-only in-memory archive validates
publication/template/pool identity-version immutability before registration and resolves only
the exact retained publication. It does not discover or write archived files. `RouteBoardPlan`
is immutable; schema 6 persists it with the leg at the optional `StartRoute` selector boundary.
Old schemas, default generated travel, strict landmarks and the current launcher remain separate.
See [the concrete format/algorithm](BoardGeneration.md#m610a---immutable-pool-publications-and-run-schema-6).

**Acceptance (2026-11-22):** Final focused pool/DTO/filesystem/route-leg/landmark verification
passed 192/192 with no skipped tests or unexpected error diagnostics. Filesystem comparison
against the authorized baseline, scoped diff, documentation links and diagnostics passed.
Independent Reviewer PASS found no material issues. The selection-policy tests do not yet pin
a golden output vector; this is a non-blocking coverage limit, not a claim of algorithm drift.
M6.10b/c remain Planned and the separate Check board report is untouched.

### M6.10b - Assignment UI and integrated authoring acceptance

**Status:** `Done` - owner usability accepted on 2026-11-24 after confirming the corrected
map names, following the reported generated/pooled route exercise. Technical delivery and
independent review passed on 2026-11-23. Implementation was authorized on 2026-11-23 after
commit/push of M6.10a as `748622d679512b7c4d251c702b65383f6815e0f2`;
branch `M6/10b/SegmentPoolAuthoring`.
**Dependencies:** M6.10a passed/reviewed, including schema/selection/save contracts and exact
child scope. Reuse the current library, assignment panel, window, launcher and context; freeze
exact file/test paths before Ready rather than creating another grid editor by default.

**Closed writes (project-relative, 2026-11-23):**
`Assets/Editor/BoardAuthoring/BoardTemplateDocument.cs`,
`Assets/Editor/BoardAuthoring/BoardDocumentStore.cs`,
`Assets/Editor/BoardAuthoring/BoardPoolAuthoring.cs` (if an owning helper is needed, with Unity-generated metadata),
`Assets/Editor/BoardAuthoring/BoardAssignmentPanel.cs`,
`Assets/Editor/BoardAuthoring/BoardAuthoringWindow.cs`,
`Assets/Editor/BoardAuthoring/BoardTestPlayLauncher.cs`,
`Assets/Scripts/Presentation/Runtime/BoardAuthoringTestContext.cs`,
`Assets/Tests/EditMode/UnifiedBoardAuthoringTests.cs`,
`Assets/Tests/EditMode/BoardAuthoringWindowTests.cs`,
`Assets/Tests/EditMode/BoardAuthoringTestPlayTests.cs`,
`Assets/Tests/PlayMode/BoardAuthoringIsolationTests.cs`,
`Docs/BoardGeneration.md` and this roadmap. No Core policy/DTO changes, campaign activation,
resource panel, solver correction, scene, prefab, package, settings or existing metadata writes.
The owner's existing `AGENTS.md` change remains authorized baseline; parent `Boards/` is not
inspected or modified. External authoring tests use disposable temporary roots only.

**Authoring file contract:** Save a route manifest inside an Editor-only envelope with
`authoringSchemaVersion: 2`, exact `publication`, `worldJson`, `templateJsons` and a retained
`poolVersions` high-water ledger. Initial envelope schema 1 remains readable. The domain
publication schema remains 1. Reopen retains those exact artifacts; live library drift must
fail activation instead of silently changing a same-version reference. Raw schema-1 manifests
may be explicitly imported against the current library, then saved as an envelope. Sandbox
roots retain the captured artifacts for diagnostics only; Stop never grants persistent resume.

**Acceptance:** Show stable route/segment identities, names, endpoints and resolved catalog,
with explicit source modes: generated, fixed assignment, pool. Add/remove compatible exact
template/version/variant entries to an independently saved, undoable pool draft. Display entry
counts and equal probabilities. Saving/forking a map never changes membership implicitly;
membership changes do not edit the grid or active publication. Renames/sort order are not identity.
Empty configured pools, duplicate entries, dangling references and incompatible candidates are
actionable refusals, not ordinary generation or lower-probability pools.

Preview every segment source, full candidate set, publication version, explicit seed/resources
and the resulting retained choices before activation. A fixed seed/candidate publication yields
the same choices; preview/Cancel do not advance RNG, publish or change documents/scenes. Start
uses the captured plan and full preflight. Preserve the existing one-route isolation, active
context replacement refusal, Stop/draft/scene recovery and fixed-assignment mode. Campaign
activation remains unavailable; ordinary content does not invoke legacy landmark completion.

**Required checks:** Pool document round-trip, independent dirty/undo/redo, external-file conflict,
saved-board reuse across two segment pools, missing version/variant and membership refusal;
native wide/narrow pointer/keyboard operations and seed preview without RNG or draft mutation.
Graphics PlayMode travels generated entry -> pooled middle -> pooled final through real reloads
with the same root, publication and exact chosen boards. Prove independent board/tool/link state,
rejected-command costs, unchanged day before final arrival, one final commit and checkpoint retry
without reroll. Retain fixed-assignment/shared/strict Radio Tower regressions and old/new save
fixtures from M6.10a. The owner exercises the new pool workflow only; do not repeat already
accepted fixed-assignment usability as if it were still missing or claim balance acceptance.

**Implementation (2026-11-23):** The existing window exposes independent Route Sources with
generated/fixed/pool modes, explicit exact entries, compatible candidates and equal odds.
The shared document/store own undo/redo, external conflicts, guarded atomic save and an
Editor-only snapshot envelope. Reopen retains exact world/templates; live drift blocks Save
or activation. Refresh never forgets missing artifact evidence; pool version history survives
source removal and Save/Open. Separate Save As preserves drafts after conflicts or a changed
root. A captured seeded preview starts that same immutable plan through the existing
launcher/context; scene and independent draft recovery remain shared with fixed-assignment
tests. Stable sandbox identity makes repeated publication/seed previews deterministic without
changing production IDs or the Core policy. No production campaign opt-in or post-Stop resume.

**Technical acceptance (2026-11-23):** Final focused EditMode verification passed 195 cases with
zero failures; two existing camera/Untitled-scene prerequisite cases were explicitly skipped,
not counted as PASS. Complete sandbox PlayMode passed 33/33, and actual Player compilation
confirmed the Editor context is absent. Native wide/narrow controls, pool draft/conflict/reopen,
real Edit/Play/Edit and generated/pooled/final travel with checkpoint failure/retry passed.
Independent Reviewer PASS closed the artifact-forgetting, recreated-pool-version and missing
Save As findings with regression tests. Save As tests cover the transaction through the window
API but not the native Ctrl+Shift+S dialog and use an empty source set; these are non-blocking
coverage limits. Scope, owner-baseline integrity and documentation checks passed.
At that checkpoint, owner acceptance was pending only for the new pool workflow, not the
already accepted fixed three-map exercise. M6.10c is not started and the separate Check board
issue is untouched.

**Owner feedback and bounded correction (2026-11-23):** The owner reported that generated-entry
and pooled middle/final travel appeared to work, with same-seed repetition understood. The
remaining usability report is the Pool chooser showing generated template IDs rather than
saved board names. The correction displays filenames/version/variant in the chooser, members
and preview, retains exact IDs in tooltips/details and removes accidental slash-delimited Unity
submenus. Write scope is the existing pool helper and launcher, their three existing EditMode
fixtures and these two owning documents. No user maps, identities, DTOs, RNG or runtime changes.
Focused label/rename/seed-identity, preview/Cancel/Start and native 1280/640 checks passed 3/3;
preview details retain exact variants even when flat labels collide on slash/backslash/hyphen.
Independent Reviewer PASS closed that variant-detail finding. The earlier gameplay gates were
not rerun for this display correction. This feedback is not a claim that every manual
acceptance scenario was exercised.

**Owner acceptance (2026-11-24):** The owner confirmed that the corrected map names make sense
and the result looks sensible. Together with the earlier reported generated/pooled route
exercise, this closes the new pool-workflow usability gate. It does not claim a fresh automated
run, every manual scenario, balance acceptance or production activation. M6.10c remains Planned;
the separate Check board TimeLimit is unresolved. This closeout changes documentation only.

### M6.10c - Resource balance panel for boards, segment pools and routes

**Status:** `Done` - implementation authorized on 2026-11-25 following the completed axe
prerequisite. Technical verification and independent re-review PASS completed on the same date;
the owner then accepted the corrected display as working and authorized continuation.
**Priority:** P2, alongside practical pool authoring and before bulk route-content balancing.
**Dependencies:** M6.10a resource/catalog and immutable publication contracts; M6.10b pool/route
selection and edit notifications. Freeze exact analyzer/panel/window/test paths before Ready.
The board-level analyzer may be implemented first within that scope, without pretending that
unfinished pool or route integration already exists.

**Panel write scope (project-relative, frozen before implementation):**
`Assets/Editor/BoardAuthoring/BoardResourceAnalysis.cs` and its Unity-generated `.meta`,
`Assets/Editor/BoardAuthoring/BoardResourcePanel.cs` and its Unity-generated `.meta`,
`Assets/Editor/BoardAuthoring/BoardAuthoringWindow.cs`,
`Assets/Editor/BoardAuthoring/BoardPoolAuthoring.cs`,
`Assets/Tests/EditMode/UnifiedBoardAuthoringTests.cs`,
`Assets/Tests/EditMode/BoardAuthoringWindowTests.cs`,
`Assets/Tests/EditMode/BoardAuthoringTestPlayTests.cs`, `Docs/BoardGeneration.md` and this roadmap.
The accepted uncommitted axe correction and owner-staged configuration remain baseline, not
new panel changes. No runtime, save DTO, catalog asset, scene, package or settings changes are
authorized for this panel. Parent `Boards/` remains uninspected and unchanged. This scope does
not authorize commits, pushes, new branches, solver changes or benchmarks.

**Owner rule clarification (2026-11-24):** An acquired axe has no durability or use limit during
the current run. Its existing turn, Food/satiety and noise costs remain. Death or any other
terminal run end discards all tools and all future backpack/side-pocket contents; ordinary
travel and Continue do not. Profile knowledge remains separate. This does not approve unlimited
shovel use. The owning contract is sections 13.1, 13.2 and 27.9 of
[GameDesignContract.md](GameDesignContract.md#13-narz%C4%99dzia).

**Required predecessor - axe lifetime correction:** `Done` on 2026-11-24. The owner authorized
programming work while initially prohibiting Unity, then lifted that restriction on the same
date. Implementation, focused Unity validation and independent Reviewer PASS support final
acceptance. That prerequisite did not deliver the resource panel; the panel starts separately
on 2026-11-25.

**Approved save policy (2026-11-24):** Unlimited axe use also applies to retained saves,
including zero-charge axes, as explicitly confirmed by the owner. Preserve exact instance IDs,
stored charge snapshots and all other run data. No refill, player reset, DTO change or schema
bump is needed: the current definition supplies the reusable policy. Positive initial snapshots
remain compatibility data, not a limit. Finite-use tools and unknown definitions retain their
existing semantics.

**Closed implementation writes (project-relative):**
`Assets/Scripts/Core/State/ToolDefinition.cs`,
`Assets/Scripts/Core/Turns/Resolution/ToolUseQuery.cs`,
`Assets/Scripts/Core/Turns/Resolution/TurnResolver.cs`,
`Assets/Scripts/Core/Generation/Landmarks/LandmarkSolver.cs`,
`Assets/Scripts/Presentation/Runtime/HUD/ToolContentCatalog.cs`,
`Assets/Scripts/Presentation/Runtime/HUD/AxeContent.cs`,
`Assets/Scripts/Presentation/Runtime/HUD/ShovelContent.cs`,
`Assets/Scripts/Presentation/Runtime/HUD/ToolHudPresenter.cs`,
`Assets/Scripts/Presentation/Runtime/Interaction/InteractionPresenter.cs`,
`Assets/Scripts/Presentation/Runtime/Interaction/GroundToolPresenter.cs`,
`Assets/GameData/Tools/Resources/ToolDefinitions.json`,
`Assets/Tests/EditMode/AxeObstacleTests.cs`,
`Assets/Tests/EditMode/InteractionQueryTests.cs`,
`Assets/Tests/EditMode/RunStateTests.cs`,
`Assets/Tests/EditMode/PersistenceDtoTests.cs`,
`Assets/Tests/EditMode/ToolPickupTests.cs`,
`Assets/Tests/EditMode/RadioTowerLandmarkTests.cs`,
`Assets/Tests/EditMode/LandmarkSolverTests.cs`,
`Assets/Tests/PlayMode/ToolHudPresentationTests.cs`,
`Assets/Tests/PlayMode/ToolPickupPresentationTests.cs`,
`Assets/Tests/PlayMode/AxePresentationTests.cs`,
`Docs/GameDesignContract.md` and this roadmap. Existing owner-staged `AGENTS.md` and settings
changes are preserved, not included; parent `Boards/` is not inspected or modified. No Unity
asset moves, metadata, scenes, prefabs, packages or generated-project edits. Validation uses
isolated temporary saves, not player data. The only settings exception is Unity's permitted
`SENTIS_ANALYTICS_ENABLED` token; the owner's staged settings blob remains unchanged.

**Prepared behavior and validation boundary (2026-11-24):** Tool actions declare a charge cost
of zero or one; reusable chopping keeps normal accepted turn/Food/noise costs without spending
a charge or emitting a charge-spent event. Instance/target snapshot checks and free rejection
remain. Runtime and solver use the same axe lifetime; equipment, pickup/replacement and ground
labels no longer imply depletion. Regressions cover more than three uses with retained
0/1/3 snapshots, unchanged save data and schema 1-6 readers, zero-charge pickup, stale/rejected
commands, finite-use tools and fresh-run reset after death or victory. Existing travel/Continue
checks passed. Source compilation first passed through .NET for both EditMode and PlayMode
assemblies and their domain/runtime dependencies. After the owner permitted Unity, the final
focused set passed 321/321 EditMode cases and 69/69 graphics-enabled PlayMode cases, with no
skips: tool presentation 32/32 plus route/isolation and production lifecycle 37/37. Rendered
HUD and exchange labels passed desktop/narrow pixel and fit checks. The solver fixture's stale
20-Food ration expectation was aligned with the existing accepted five-Food raspberry reward;
no reward or route cost changed. The remaining exchange screenshot expectation now requires
the reusable axe name without a charge counter. The
separate pre-existing Check board TimeLimit issue is not claimed fixed. M6.10c must not be
accepted with unvalidated or contradictory axe behavior.

**Acceptance (2026-11-24):** Independent Reviewer PASS found no material bugs or regressions.
The approved lifetime, retained-save policy, finite-use compatibility, presentation and
run-boundary checks have evidence; the axe correction is complete, not a resource-panel
delivery. The untouched `UseToolCommand.ExpectedCharges` XML comment still overstates the
counter's replay protection for zero-cost actions; this is a non-blocking documentation note,
not a gameplay defect. Baseline/scope checks preserve the owner's staged changes and map files.

**Expected outcome:** A fast, compact side panel makes authored resource supply visible while
painting/editing: current board/variant, selected segment pool and selected route. In narrow
windows the same information is accessible without hiding editing controls or causing overlap.
No Play Mode or solver search is required to inspect the numbers.

**Acceptance:** Count actual spawns and authoritative catalog/binding rewards once, never both
the entity and its item/source metadata. Show counts by resource/content, total Food, nominal
Health restoration and tool instances by definition; show initial charge totals only for tools
whose accepted policy is finite-use. Count axes as units without a charge total. Keep starting
inputs separate. Unknown definitions and conditional rewards are explicit, not guessed or zero-filled.
Gross authored supply is not reachable/collected supply, effective healing, net Food after turns
or proof that a board is solvable. Do not change rewards or automate balance decisions.

Show per-candidate values and equal-probability minimum/arithmetic-mean/maximum for one draw
from each segment pool. Route values sum one candidate contribution per segment, including
fixed assignments. Do not treat total stock across all alternative maps as one journey's supply.
For Food alternatives 10/30 and a fixed segment of 5, expect route min/mean/max 15/25/35, not 45.
Label library totals separately if present; extrema for separate resource types may belong to
different combinations. Reused templates count per placement, not once per unique file.

Generated segments contribute concrete values only from their actual seeded/addressed snapshot.
Otherwise mark the segment unknown and any remaining sum as a partial authored subtotal, not
the whole route. Exact seed-selected route totals, when available, are separate from pool
estimates. Refresh after paint/delete, undo/redo, variant switch, membership/reward/publication
changes; stale/invalid data is visibly marked. Work from detached source data without changing
RNG, history, selection, runtime state, files, publication or player saves.

**Required checks:** Hand-calculated empty/one/many candidate and multi-segment fixtures; exact
Food/medicine/tool definitions including retained aliases; axe units without fictitious charge
totals and finite-use tools with actual initial charges; no entity/binding double counting;
independent variants; duplicate-copy handling; one template on two segments; fractional means;
independent resource extrema; missing/unsupported definitions; generated unknown versus exact
seed snapshots; frozen seed-selected totals. Native wide/narrow checks cover panel visibility,
edit/undo refresh and unchanged draft/RNG/context. Use small deterministic fixtures, not a seed
benchmark or an implicit promise of tactical balance. Owner acceptance asks whether the numbers
are useful for comparing rich/poor routes, not for measured proof of difficulty or reachability.

**Implementation checkpoint (2026-11-25):** Read-only Board/Pool/Route panel and detached
analysis are implemented. Six focused EditMode checks pass, including hand-calculated route
15/25/35, fractional expectations, aliases, conditional/hidden rewards, finite shovel charges,
reusable axe units, per-resource extrema, repeated placements, exact seed snapshots and native
1280/640 refresh/isolation. Final graphics-enabled authoring validation passed 202 EditMode
cases with zero failures: document 58, unified authoring 30, window 41, launcher 35 and pool
publication 38. Two existing launcher cases explicitly skipped because this batch session lacks
their clean unnamed camera-scene prerequisite; these are not passes. Native layout validation
preserves canvas pixel thresholds and tests actual Add Outcome after both outer and inspector
scrolling. Resources and the inspector share the canvas-height column with separate bounded
viewports. Initial independent review found two invalid-input/error-lifetime defects; both
were corrected and covered by a native regression for missing/null/wrong-type membership
fields and a capture failure retained across unchanged repaints. Independent re-review PASS on
2026-11-25 closed both findings and found no new material regressions. Technical verification
is complete. No runtime changes
or new PlayMode/Player-compilation claims are made. Owner usefulness/usability is not inferred
from automated results.

**Owner feedback correction (2026-11-25):** Route totals update correctly when the owner changes
the first fixed map, but Board displayed `No board` without an open draft. Board now inspects
the selected segment's captured fixed map directly when no draft is open, with exact saved
identity and resource details. When a draft is also open, explicit Draft/Segment map controls
keep its supply separate from captured route data. Pooled segment inspection uses the shown
test seed's exact choice; uncaptured generation remains unknown. The focused native regression
passes at 1280/640 GUI-point widths, including fixed-map replacement/undo and independent draft
selection. The full window fixture passed 42/42 live EditMode cases with no failures or skips;
independent read-only review PASS found no material defects in this correction. The pooled
seed-selection and generated/invalid Board-source branches were reviewed statically rather
than added to the new native case; Draft/Segment map pointer switching is covered at 1280.
This correction does not change route aggregation or imply owner acceptance, and the earlier
202-case authoring result is not claimed as a fresh rerun.

**Owner acceptance (2026-11-25):** The owner reported that the corrected resource panel appears
to work and requested continuation, after previously confirming route recalculation while
changing fixed maps. This closes the practical usability gate for M6.10c and the delivered
M6.10 editor/sandbox scope on the existing technical evidence and independent reviews. It is
not a fresh automated run, measured difficulty/balance acceptance, proof of reachability,
production campaign activation, every manual scenario or resolution of the separate Check
board TimeLimit. The two skipped camera-scene prerequisites and documented test gaps remain
as recorded; no additional coverage is inferred. This closeout changes documentation only.

---

# M7 - Playtest Repairs and Opening Warm-up

### Owner-Directed Closeout - 2026-11-12

The owner instructed: leave M7.21 and M7.26 for later and finalize the rest. This closes
the remaining M7.8, M7.17, M7.20 and M7.24 acceptance records on the existing technical
evidence and independent reviews, with the limitations below. It is a scoped owner-directed
acceptance, not a new manual smoke, listening result or measured human-playtest verdict.

M7.21 and M7.26 are `Deferred`, not `Done`. The interim player mirroring remains; directional
art is not implemented. The missing-atlas incident remains unresolved, without a confirmed
cause or repair. Its deferral accepts that known risk for this M7 closeout only.

Remaining listening, desktop/narrow owner inspection, actual OS-window resize and the
unreported medical, terminal-reader and specific checkpoint smoke checks remain `Not run`.
They are accepted limitations for this closeout, not retroactively passing measurements.
The unrecovered original corner-trap seed also remains unrecovered. Dated implementation
and smoke records below describe their original checkpoints; this decision supersedes
their pending M7 acceptance status without rewriting the evidence.

This documentation-only closeout changes only this roadmap and `Docs/Testing.md`. It does
not amend the separate M4.9/M6.6 acceptance records or supply any additional human evidence.
It does not start stones, authoring tools, M8 or M10; those tasks retain their own dependencies
and authorization requirements. Consult their owning records rather than inferring their
status from this M7 closeout.

**Planning date:** 2026-10-28. The owner authorized execution of this repair milestone on
2026-10-29 before the outstanding M4.9 and M6.6 human gates. Individual card statuses below
record implementation progress; the authorization does not close either earlier gate or
claim human-session evidence. This milestone precedes the expanded vertical slice.

**Reported evidence:** The owner's three session screenshots are observations, not a recovered
seed or a confirmed technical diagnosis. Screenshot #1 shows white regions around Field Notes
and the tool/legend controls. Screenshot #2 shows a residual legend, a Day-like backing layer
and overlapping Field Notes text. Screenshot #3 shows a corner with two nearby zombies after
the player had already moved; it does not establish the original spawn or prove that every
initial command sequence was fatal. The brief player flash, previous-board wall fragment,
blinking icon, long footstep, missing resource gains and alignment issues were also reported.

| Reported issue or requested change | Owning card |
| --- | --- |
| First route choice only after a tutorial-like warm-up first day | M7.1 |
| Player visible before Day intro ends; white backgrounds; previous-board wall fragment; residual legend/Day layer | M7.2 |
| Duplicate/offset Field Notes label and icon blinking on each step | M7.3 |
| Footstep stretches beyond a single short step | M7.4 |
| Missing `+X` beside Food/Health for the rest of the turn | M7.5 |
| Suspected unavoidable corner spawn with two zombies around day four | M7.6 |
| Board and Food/Health group not centered; resource text clipped | M7.7 |
| Complete multi-board/day regression and owner smoke acceptance | M7.8 |

### Follow-up session scope - 2026-11-03

The owner requested further planning: first route choice after 3-5 boards rather than one;
west/east choices matching physical left/right; keyboard-complete menus/gameplay; F to toggle
interaction, Q/E object cycling and Space confirmation there, with free 90-degree Q/E visual
turns in idle walking mode; zombie attack animation/audio;
an illustrated Controls view; and familiar berry-bush/carrot/first-aid content before a backpack.
These are requirements and observations, not proof of a specific defect or deliberate removal.
The picker already has some arrow/Enter support; verify complete reachability and feedback.
The owner subsequently understood the Radio Tower screenshot and asked to leave it as-is;
there is no landmark-redesign or hammer-acquisition task in this follow-up.

M7.9-M7.18 expand the release gate without rewriting M7.1-M7.7 history or M7.8's technical
results. The old issue table describes 2026-10-28; M7.9 owns the new first-choice target.
Repairs do not wait for an M7.8 owner Accept that they may help enable. M7.8 retains its original
scope; M7.17 supplies the integrated follow-up evidence. One combined owner smoke may cover both
with explicit criteria/verdicts. Planning does not start code or waive M4.9/M6.6. Complete the
expanded M7 gate before stones and further slice content.

| Follow-up requirement | Owning card |
| --- | --- |
| First choice after 3-5 completed boards in one opening day | M7.9 |
| West left, east right | M7.10 |
| All current menus/dialogs operable from the keyboard | M7.11 |
| F toggles interaction; Q/E previous/next object; Space confirms | M7.12 |
| Keyboard diagram/contextual bindings in main/pause Controls | M7.13 |
| Investigate/restore zombie attack animation/audio | M7.14 |
| Restore visible, usable berry-bush and carrot food | M7.15 |
| Restore first-aid presence and domain healing | M7.16 |
| Mouse-free opening/travel/action/resource regression and owner verdict | M7.17 |
| Idle Q/E turns visual facing left/right by 90 degrees, free of gameplay effects | M7.18 |

---

## `M7.1` - Warm-up first day before the first route choice

**Status:** `Done` (2026-10-29)
**Priority:** P1
**Related contract:** sections 7, 9, 18 and 20; accepted route-leg/intro rules in M3.11-M3.12.

**Owner authorization (2026-10-29):** Proceed with M7 before the outstanding M4.9 and M6.6
human-session gates. This does not close either gate or claim player-test evidence.

**Rationale:** Choosing a route before experiencing movement, turns and an exit asks for a
strategic decision before the player has practical context.

**Reported/current behavior:** The owner encountered route choice before the first Day screen.
Verify the production New Game/new-run flow rather than assuming an isolated test matches it.

**Expected outcome:** A new run starts with a short, controlled first day that serves as a
warm-up. The first meaningful route choice is offered only after that day is completed.

**Scope:** Amend the opening-flow contract, author bounded opening content using existing
movement/intent/exit rules, and integrate its start, completion, Day presentation and first
route-choice checkpoint. Before Ready, specify the opening's board count, stable address,
initial threat/supply and how it counts toward the campaign and landmark days. Reconcile the
former immediate-choice assumption without treating a node ID as a board address.

**Opening definition:** One automatically started, one-segment Day 1 leg from
`shelter.warm-up` to `forest.start`, with stable edge `road.shelter-warm-up` and segment
`segment.shelter-warm-up.day1` using `ordinary.board.v1` generation version 2. It uses the
existing Day 1 budget (zero enemies, 2–5 food items), starts with 100 health/food and grants
no tool. Successful exit completes Day 1; the first player-selected leg begins Day 2, moving
the shortest Radio Tower arrival from Day 5 to Day 6. Existing saves at `forest.start` or an
active leg continue unchanged. See the accepted opening-flow contract in section 27.2 of
`Docs/GameDesignContract.md`.

**Non-goals:** No new tutorial engine, forced tool grant, new mechanic, atlas knowledge reset,
automatic route recommendation, or silent change to later landmark/finale pacing.

**Dependencies:** M3.12 and the explicit opening-flow contract amendment before implementation;
the milestone's earlier-gate scheduling rule still applies.

**Allowed file area:** Core Session/Travel/World and persistence only where required; opening
GameData; Presentation Day/RouteChoice; focused EditMode/PlayMode tests; the owning contract and
flow documentation. Enumerate exact assets before Ready; no blanket scene/settings changes.

**Acceptance criteria:** New Game and a fresh run after death begin in the warm-up without a
route modal. Only successful first-day completion unlocks the first route choice, exactly once;
death or interrupted setup does not. The first choice begins the intended next day without
skipping or double-counting days/segments. Ordinary accepted/rejected command rules and profile
knowledge remain unchanged. The flow is usable without lengthy instructional text.

**Test plan:** EditMode opening/completion/death/checkpoint sequences; PlayMode real New Game,
new run, first exit, first route choice, rapid input and Continue at each supported boundary;
manual first-time-player warm-up smoke. Include scene reload and failed checkpoint retry.

**Save and compatibility impact:** Preserve existing active route/address/template selections.
Define an explicit old-run policy before changing flow; version/migrate any new persisted phase.
Do not prepend a warm-up to an already-started run, replay its reward, or erase profile data.

**Required handoff:** Before/after flow and day/address table, authored opening limits, contract
amendment, checkpoint/migration matrix and observed opening smoke outcome.

**Implementation (2026-10-29):** The production New Game/new-run/restart flow starts the
opening before any route modal. Existing active and checkpoint saves retain their original
boundary and numbering. Section 27.2 of `Docs/GameDesignContract.md` records the before/after
flow, address and compatibility matrix. Technical validation covers the real Main scene,
New Game, death/restart, Continue, first exit/choice, duplicate outcomes and failed
start/intro/completion checkpoint retries. Recovery also covers pending exit discovery,
scene reload at the first choice and a failed first route-selection save without replaying
arrival or allocating a second leg. Full EditMode passed 1239 tests with the existing
Explicit seed-milestone skip; graphics PlayMode passed 193/193. Independent review passed
after the recovery corrections. The Day 1 production-canvas
capture was recorded at 640x480. No first-time-player response or owner smoke acceptance is
claimed; the integrated human/visual acceptance remains an explicit M7.8 gate.

---

## `M7.2` - Clean Day, board and overlay presentation boundaries

**Status:** `Done` (2026-10-29)
**Priority:** P1
**Related contract:** sections 18 and 20; M3.12 Day/board publication contract.

**Rationale:** A previous frame or hidden panel leaking into the next view obscures the board
and makes unrelated UI appear to own the Day backdrop.

**Reported/current behavior:** The player briefly appears while the first Day screen is loading.
Opening Field Notes exposes white areas behind the legend control and tool slots (screenshot
#1). Later boards show a fragment resembling the preceding board's top wall; screenshot #2
retains legend content and a Day-like backing layer during gameplay. Root causes are unverified.

**Expected outcome:** Each presentation state draws only its own intended layers, with no stale
camera regions, previous-board imagery, white fill or orphaned overlay/background.

**Scope:** Inspect the production camera/viewport clearing, canvas sorting, visibility and
board-publication lifecycle; fix the owning boundary rather than covering artifacts with a
new panel. Define visibility for setup, Day, gameplay, legend, Field Notes, route choice and
terminal states. Close/dispose or explicitly restore overlays at board boundaries.

**Non-goals:** No art redesign, gameplay change, new rendering package, unexplained camera
clear-color workaround, or widening of the inspectable board behind modal content.

**Dependencies:** M3.12, M5.7 and coordination with M7.1's opening flow.

**Allowed file area:** Presentation Day/Board/Camera/HUD/Legend/FieldNotes and their lifecycle
integration; graphics PlayMode tests. List any necessary scene/prefab assets before Ready.

**Closed write scope (2026-10-29):** `Assets/Scripts/GameManager.cs`,
`Assets/Tests/PlayMode/GameSessionLifecycleTests.cs`, `Docs/Testing.md` and this roadmap.
No scene, prefab, package, project setting or domain/save change is required.

**Acceptance criteria:** From the first rendered setup frame until Day ends, the player, board
and gameplay HUD are hidden. Gameplay has no Day backing layer. Opening/closing either overlay
does not recolor unrelated regions; closing or leaving a board leaves no legend/Notes residue.
The tool band never contains previous-board pixels. Cancellation, rapid toggles, resize,
Continue and subsequent day/segment transitions restore one coherent view and input ownership.

**Test plan:** Graphics PlayMode frame/pixel assertions before/during/after Day and overlay
changes, with visibly distinct consecutive board fixtures; repeated legend -> Notes -> close ->
next board/day sequences; desktop/portrait resize and animation-disabled parity. Inspect the
actual production scene through Unity CLI/Pipeline, followed by owner visual smoke.

**Save and compatibility impact:** Presentation state only; no persisted camera image, modal
draft or new run/profile schema. Resume must project the existing committed boundary.

**Required handoff:** Reproduction and diagnosed owner for each reported artifact, visibility
matrix, before/after frames and explicit evidence that no old-board pixels survive.

**Implementation (2026-10-29):** Production regressions reproduce an unmasked world during
Day, uncleared pixels outside the reserved gameplay viewport and a legend retained under
Notes. The lifecycle now owns the world camera mask, a full-viewport no-object clear using
the authored camera background, overlay closure and cancellation of delayed Day callbacks.
The visibility matrix and focused graphics procedure are in `Docs/Testing.md`. Render-target
checks cover desktop/portrait, consecutive tinted boards and both animation modes. The
reported historical screenshots are not claimed as exact reconstructed frames; owner visual
smoke remains open at M7.8. Full graphics PlayMode passed 196/196 and independent review
passed; no scene, prefab, domain or persistence format changed.

---

## `M7.3` - Stable Field Notes control, label and input lifetime

**Status:** `Done` (2026-10-29)
**Priority:** P1
**Related contract:** sections 4, 5.4 and 18; M5.7 observation/read-only ownership.

**Rationale:** A persistent journal control should remain legible and stable while the board
resolves turns, rather than appearing to be recreated with each movement.

**Reported/current behavior:** The Field Notes label looks doubled or slightly offset, and the
icon blinks with player steps. The owner permits moving the label one cell to the right if
needed; that is a layout option, not evidence that offset alone fixes duplicate ownership.

**Expected outcome:** One visible control and one label occupy a stable reserved HUD area,
without overlapping the legend or being hidden/recreated on ordinary accepted steps.

**Scope:** Resolve duplicate creation/subscription or visibility refresh only if reproduced;
separate per-turn data refresh from control lifetime; align the label with the shared layout
from M7.7. Preserve independent modal/pause input owners and free journal access.

**Non-goals:** No fact-trigger changes, undiscovered-rule hints, new journal content, or arbitrary
label offset used to hide a second rendered instance.

**Dependencies:** M5.7; shared layer rules from M7.2 and layout agreement with M7.7.

**Allowed file area:** Presentation FieldNotes/HUD/Legend layout and lifecycle; focused PlayMode
tests. No domain/persistence changes or asset edits outside an explicit Ready allowlist.

**Closed write scope (2026-10-29):**
`Assets/Scripts/Presentation/Runtime/FieldNotes/FieldNotesPresenter.cs`,
`Assets/Tests/PlayMode/FieldNotesPresentationTests.cs` and this roadmap.

**Acceptance criteria:** Exactly one active Notes control/label is rendered. Movement, Wait,
resource refresh and rejected commands do not blink, duplicate or shift it. Open/close, pause,
death, new run, scene reload and Continue retain correct ownership without leaked listeners.
Text fits and does not overlap at desktop and portrait sizes, including post-death resize.

**Test plan:** Production PlayMode hierarchy/lifetime and frame-visible glyph checks across
several turns, repeated toggles, scene reload/death/new run, resize and rapid input; verify
opening/canceling remains free and cannot release another modal's movement block.

**Save and compatibility impact:** None. Profile facts remain owned by the existing durable model.

**Required handoff:** Proven duplicate/blink cause, control ownership and refresh rules, lifecycle
assertions and before/after label captures.

**Implementation (2026-10-29):** The hover reproduction retained the book tooltip after its
button was hidden, allowing the close tooltip to occupy the same root-level rectangle.
Tooltips now belong to their controls and close explicitly at view/lifecycle transitions.
The book keeps one UI lifetime and a stable visual while temporary busy states still block
interaction; no per-turn control recreation or arbitrary duplicate-hiding offset is used.
Focused coverage executes Move, Wait and rejection, checks stable identity/position/color,
and compares actual idle/busy book pixels at 1280x720 and 320x480. Existing cases retain
pause/modal ownership, death/new run/reset and post-death resize coverage. Captures remain
outside the project at `%TEMP%/HB-M73-control-<width>x<height>.png`.
Full graphics PlayMode passed 197/197; after the final close-tooltip placement correction,
the complete Notes fixture passed 7/7 with visible desktop/portrait hover assertions.
Independent review passed. The owner visual smoke remains part of M7.8.

---

## `M7.4` - One short footstep per accepted player step

**Status:** `Done` (2026-10-29)
**Owner correction (2026-11-05):** The report concerned the lingering mechanical noise footprint,
not the authored audio length. M7.19 restores full clip playback and retains cancellation/mute
ownership. The exact requested domain lifetime remains to be clarified; this historical card
does not authorize changing the Noise/Listener rule or treating audio restoration as that fix.
**Priority:** P2
**Related contract:** sections 9, 10 and 18; presentation must not own turn resolution.

**Rationale:** A step is a short discrete cue, not a sustained sound trailing across later turns.

**Reported/current behavior:** The movement sound lasts too long for a single step/turn.

**Expected outcome:** Each accepted player-cell advance produces one brief non-looping step
cue contained within that movement's presentation, without a tail into the next turn.

**Scope:** Inspect the actual clip, playback settings, trigger count and cancellation/transition
lifetime. Trim/select the appropriate authored cue or bound playback as required. Cover ordinary
movement and any existing action that advances the player; preserve sound settings and mute.

**Non-goals:** No new audio system, change to the domain Noise/Listener footprint, turn timing
stretched to fit a long clip, or changes to unrelated axe/enemy/audio assets.

**Dependencies:** Existing accepted movement/replay path; coordinate cancellation with M7.2.

**Allowed file area:** Player-movement audio presentation and focused PlayMode tests; only the
exact step clip/import settings or prefab explicitly listed before Ready.

**Closed write scope (2026-10-29):** `Assets/Scripts/PlayerScript.cs`,
`Assets/Scripts/Presentation/Runtime/BoardEventPresenter.cs`,
`Assets/Tests/PlayMode/PlayModeInfrastructureTests.cs` and this roadmap.
The authored clips and import settings remain unchanged.

**Acceptance criteria:** One accepted step triggers one short cue, with no loop, stacking or
next-turn tail during rapid steps. Rejected movement, Wait and non-moving actions trigger no
player footstep. Recovery/Continue does not replay a step; board change, death and cancellation
leave no orphaned playback. Animation-disabled behavior is explicit and preserves mute settings.

**Test plan:** PlayMode trigger-count/duration/cancel/rapid-step cases and muted/disabled-animation
cases; listen to isolated and consecutive production steps in owner audio smoke. A mocked audio
call alone is not evidence that the actual clip sounds short.

**Save and compatibility impact:** None. Gameplay noise strength/lifetime and RNG are unchanged.

**Required handoff:** Clip identity, measured duration/playback limit, trigger matrix and actual
listening result, with any unavailable audio verification stated explicitly.

**Implementation (2026-10-29):** The previous handler started the complete clip after
interpolation. `scavengers_footstep1.aif` measures 0.884989 seconds and
`scavengers_footstep2.aif` 1.047596 seconds. Player movement and atomic pushing now start one
non-looping cue on a player-owned source at presentation start, bounded by the shorter of
100 ms and the movement duration. Completion, cancellation, recovery, disposal and player
disable stop only that source; unrelated effects retain their shared source. Instant or
animation-disabled movement is explicitly silent rather than leaving deferred playback.
Wait, rejected commands and enemy movement do not produce a player step. Rapid steps reuse
one source; saved/live mute settings remain respected. Tests check actual imported sample
prefixes, scheduled stop, trigger counts and cancellation. These measurements are not an
actual listening verdict: owner audio smoke is not performed and remains open at M7.8.
Full EditMode passed 1239 tests with the existing Explicit seed skip; graphics PlayMode
passed 200/200 and focused movement/audio passed 15/15. Independent review passed.

---

## `M7.5` - Turn-scoped Food and Health gain feedback

**Status:** `Done` (2026-10-29)
**Priority:** P1
**Related contract:** sections 9, 10 and 18; existing effect-before-cost resource ordering.

**Rationale:** A changed total alone hides how much a pickup restored, especially when action
cost or enemy damage follows in the same turn.

**Reported/current behavior:** Food collection lacks an adjacent gain suffix. The same feedback
is requested for health restoration.

**Expected outcome:** The HUD shows the current total plus a separate positive applied gain,
for example `Food: 173 +10`, and the equivalent `Health: N +X`, throughout the rest of the turn.

**Scope:** Project actual accepted restoration events into a turn-scoped presentation value;
keep it through hostile/environment replay and ordinary HUD refreshes. Sum multiple applied
gains for the same resource within one turn. Clear at the next accepted turn's presentation
start or board/terminal disposal, so fast/disabled animations cannot erase it in the same frame.
Use the current resource owner; do not calculate the pickup amount from final-minus-initial totals.

**Non-goals:** No Food-to-satiety migration, new caps/balance, floating combat text, resource
mutation from UI, persisted suffix, or deferred inventory work from M10.

**Dependencies:** Existing accepted restoration events and cost policy; M7.7 reserves suffix space.

**Allowed file area:** Presentation resource HUD/event handlers and focused tests; a narrowly
scoped result/event field only if the real applied amount is unavailable, with its contract tested.

**Closed write scope (2026-10-29):** `Assets/Scripts/PlayerScript.cs`,
`Assets/Scripts/GameManager.cs`, `Assets/Scripts/Core/Session/GameSession.cs`,
`Assets/Scripts/Presentation/Runtime/BoardEventPresenter.cs`,
`Assets/Scripts/Presentation/Runtime/CommandPresentationPipeline.cs`,
`Assets/Tests/EditMode/GameSessionTests.cs`,
`Assets/Tests/EditMode/CommandPresentationPipelineTests.cs`,
`Assets/Tests/PlayMode/PlayModeInfrastructureTests.cs` and this roadmap.

**Acceptance criteria:** A +10 reward followed by Food -1 still reports `+10`, not net `+9`.
Health gains remain separate from later damage. Displayed totals always match the presented
state; suffixes use actual applied amounts, not unconditionally configured rewards. Rejection,
preview, cancel and no-gain turns create no suffix. Rejected attempts do not clear the last
accepted turn's feedback. No duplicate gain appears after recovery, reload or board replacement.

**Test plan:** EditMode event/value projection where applicable; PlayMode food/healing/multiple
gains/cost/damage, rejected attempts, animation parity, lifecycle and next-turn clearing. Pixel
checks prove both total and suffix stay visible and unclipped through the turn.

**Save and compatibility impact:** None. Gains are transient presentation of existing results,
not extra restored resources or new persisted run/profile fields.

**Required handoff:** Event-to-total/gain table, lifetime/reset rules and captures across the
pickup, later hostile phase, completed turn and following accepted turn.

**Implementation (2026-10-29):** The HUD retains independent positive gain totals alongside
its authoritative resource values. `FoodRestoredEvent.Amount` contributes Food; successful
positive `GameSession.RestoreHealth` reports its applied amount to the current board's HUD.
The existing uncapped health restoration rule is unchanged; zero, invalid and overflowing
operations do not fabricate a gain. No healing item behavior is introduced.

| Input | Total | Turn Gain |
| --- | --- | --- |
| Food reward 10 followed by cost 1 | Current authoritative Food | `+10`, not `+9` |
| Multiple applied rewards | Current authoritative resource | Sum of this replay's applied gains |
| Healing followed by damage | Current authoritative Health | Healing only; damage does not subtract from gain |
| Refresh / rejected command / preview | Current authoritative resource | Retain the previous accepted turn's gain |
| Next accepted replay / recovery / board or terminal disposal | Current authoritative resource | Clear without restoring resources |

The dispatcher resets gains once at accepted replay start, not per event or same-frame
refresh. Instant/animated paths use the same lifetime. Gain state is never saved and recovery
does not replay it. Graphics checks cover actual total/suffix text meshes at 1280x720 and
320x480; shared production viewport centering and long-value fit remain owned by M7.7.
Full EditMode passed 1241 tests with the existing Explicit seed skip; graphics PlayMode
passed 203/203, focused session/replay passed 48/48 and movement/HUD passed 18/18.
Independent review passed. No run/profile format, restoration rule or item mechanic changed.

---

## `M7.6` - Reproduce and prevent unavoidable board-entry corner traps

**Status:** `Done` - 2026-10-30. Bounded entry validation, versioned publication and saved-board
compatibility passed Unity regression and independent review. Original-seed recovery and
owner smoke remain explicit evidence limitations, not completed human gates.
**Priority:** P0 investigation; confirm the defect and affected generation version before a fix.
**Related contract:** sections 9, 12, 16 and 22; M4.3 validator and M4.5-M4.6 fallback/seed gates.

**Rationale:** Static exit reachability does not establish that a player can leave a spawn pocket
when two enemies and retained intents constrain the first accepted commands.

**Reported/current behavior:** Around day four the owner reports a closed corner with two
zombies and no escape sequence. Screenshot #3 was taken after a move; the seed, exact starting
state/resources, enemy cadence and prior commands are not yet recovered.

**Expected outcome:** A reproducible investigation distinguishes an unsafe initial layout from
a later tactical dead end. New ordinary boards reject known unavoidable entry traps through a
bounded deterministic safety rule and existing retry/fallback machinery, if the defect is confirmed.

**Scope:** Recover seed/address/generation version and initial plans where possible; otherwise
label the nearest authored fixture as synthetic rather than claiming exact reproduction. Before
Ready, declare a bounded spawn-safety criterion/horizon covering terrain, starting resources,
enemy occupancy/cadence and retained intents. Exercise legal command sequences through real
rules; diagnose whether generation, validation, composition or presentation caused the report.
Place the correction at that owner and preserve deterministic attempts and bounded fallback.

**Non-goals:** No guarantee of survival after arbitrary mistakes, full-campaign tactical solver,
global zombie nerf, free random tool, silent intent replan, or automatic activation of M9.7 replay.

**Dependencies:** M4.3, M4.5, M4.6 and the existing real turn/enemy controller. An unrecovered
original seed is an evidence limitation, not permission to claim a confirmed original cause.

**Allowed file area:** Core Generation/Validation and tests; turn/enemy or composition code only
if the investigation identifies that owner and a closed Ready scope is updated first. Relevant
generator configs/fallbacks only when explicitly listed; no unrelated landmark redesign.

**Closed write scope (2026-10-29):** `Assets/GameData/World/prototype-world.json`,
`Assets/Scripts/BoardManager.cs`, `Assets/Scripts/Core/Generation/Pipeline/BoardGenerationPipeline.cs`,
`Assets/Scripts/Core/Generation/Validation/BoardValidator.cs`, new
`Assets/Scripts/Core/Generation/Validation/BoardEntrySafety.cs` with Unity-generated metadata,
`Assets/Scripts/Core/Session/BoardAddressFactory.cs`, `Assets/Scripts/Core/Session/RouteTravelService.cs`,
`Assets/Scripts/Presentation/Runtime/OrdinaryBoardContent.cs`,
`Assets/Tests/EditMode/BoardValidatorTests.cs`, `Assets/Tests/EditMode/BoardGenerationSeedSeriesTests.cs`,
`Assets/Tests/EditMode/RouteLegTests.cs`, `Assets/Tests/EditMode/WorldDefinitionTests.cs`,
`Assets/Tests/PlayMode/GameSessionLifecycleTests.cs`, `Docs/BoardGeneration.md`,
`Docs/GameDesignContract.md` and this roadmap. No enemy/turn-rule, scene, prefab or save schema change.

**Acceptance criteria:** An initial corner/two-enemy fixture that forces death before any legal
escape within the declared criterion is rejected or corrected; a valid narrow but survivable
fixture remains accepted. Tests use actual initial intents and accepted/rejected command costs,
not only a flood fill. The chosen rule's horizon/limitations are explicit; a bounded search
timeout is not reported as proof of safety. Fixed input repeats the same decision and fallback.
There is no known unavoidable entry trap in the accepted regression/seed set, without promising
that every later player choice or whole run is safe.

**Test plan:** EditMode closed/open corners, one/two enemies, alternating cadence, blocked exits,
initial resources and a real escape sequence; actual command execution of accepted fixtures.
Run representative day/biome seeds and the 10,000-board milestone gate with a predeclared safety
metric/fallback budget. PlayMode fresh board entry plus visual intent/model parity; owner smoke
on the recovered or clearly identified synthetic case.

**Save and compatibility impact:** Any published layout change requires an explicit generator
version/legacy policy. Continue must not reroll a pinned old board or change its enemy plans
silently; a known unsafe saved board needs an explicit owner-approved compatibility decision.
No profile reset or diagnostic export containing private saves.

**Required handoff:** Confirmed facts versus missing evidence, reproducible seed/address/fixture,
initial state and failing/legal command sequences, safety bound, generator-version decision,
fallback/seed results and remaining tactical guarantees that are not proved.

**Implementation (2026-10-29):** The original screenshot's seed/resources/history remain
unrecovered. An explicitly synthetic two-enemy corner passes the old first-step metric but
fails a four-command real-controller escape check; a separate pinned v2 Day-9 series case
also lacks that bounded witness. Neither establishes the historical screenshot's cause.
Version 3 now requires a no-hit Move/Wait escape to distance three or a surviving exit in
four accepted commands at one HP/five Food. Exhaustion is a criterion failure, not proof
that the whole board has no solution. New ordinary publication uses /3; saved /1 and /2
and imported legacy RNG retain their exact old generation. The safety bound, reproduction
identity and compatibility limitations are documented in `Docs/BoardGeneration.md`.
The 10,000-board gate passed twice with zero invalid/fallback boards, identical hash and
34.18/33.64-second passes against the predeclared zero-invalid/1%-fallback/300-second limits.
Production PlayMode executes a Day-4 two-enemy witness with one HP/five Food and view/model
parity. Owner smoke and the unrecovered original seed remain explicit M7.8 limitations.
Final EditMode passed 1247 tests plus the existing Explicit seed skip; graphics PlayMode
passed 204/204. Independent review passed, with its test-coverage wording clarified.

---

## `M7.7` - Center the board and resource HUD in one responsive layout

**Status:** `Done` - 2026-10-30. Centered viewport/resource layout and persistent-discovery
placement passed graphics regression and independent review; owner smoke remains at M7.8.
**Priority:** P1
**Related contract:** section 18; existing inspectable-board and reserved-HUD rules.

**Rationale:** The board and resource readout need a consistent visual center, and neither total
nor feedback may be lost beyond the screen edge.

**Reported/current behavior:** The owner requests centering both the map and the Food/Health
readout. Screenshot #3 also shows the Health readout cut at the right edge.

**Expected outcome:** The board is horizontally centered in a defined gameplay viewport and the
Food/Health group shares that center. Reserved tool/overlay areas do not shift or crop it.

**Scope:** One responsive camera/viewport and HUD layout contract, symmetric letterboxing where
needed, board framing, resource-group alignment and stable room for M7.5 suffixes. Account for
legend/Notes/tool controls and actual text bounds at desktop, portrait and resize transitions.
Use layout/viewport math rather than moving authoritative grid/entity coordinates.

**Non-goals:** No board scaling/content changes, camera gameplay motion, art replacement,
resource renaming, new UI framework, or unrelated HUD redesign.

**Dependencies:** M7.2 layer boundaries; coordinate M7.3 controls and M7.5 feedback dimensions.

**Allowed file area:** Presentation camera/viewport/HUD layout and graphics PlayMode tests;
exact UI scene/prefab assets only if explicitly listed before Ready.

**Closed write scope (2026-10-30):** `Assets/Scripts/GameManager.cs`,
`Assets/Scripts/PlayerScript.cs`, `Assets/Tests/PlayMode/GameSessionLifecycleTests.cs`,
`Assets/Scripts/Presentation/Runtime/FieldNotes/FieldNotesPresenter.cs`,
`Docs/Testing.md`, `Docs/GameDesignContract.md` and this roadmap. No scene, prefab,
domain, save, generator, package or project-setting changes.

**Acceptance criteria:** Board and resource group have the same horizontal center in the
declared gameplay area; the area remains centered in the window with documented symmetric
reservations. Food/Health totals and `+X` fit without clipping, overlap or layout jumps as
digits change. The whole playable board remains inspectable. Repeated board/day transitions,
legend/Notes toggles and resize preserve framing without leaking old-board pixels.

**Test plan:** Graphics PlayMode bounds/pixel checks at 1280x720, a wide desktop size, 320x480
and 320x640; actual long resource values and suffixes; live resize, repeated boards and
overlay/Day cycles. Compare captures against the shared center and reserved-area contract.

**Save and compatibility impact:** None. Layout does not change board identity, grid state or saves.

**Required handoff:** Viewport/HUD dimensions and center definition, text-fit assertions and
uncropped before/after captures for every tested aspect ratio.

**Acceptance (2026-10-30):** Symmetric side reservations replace the 112 px desktop offset;
the complete board and fixed Food/Health group share the window center. Production captures
at 1280x720, 1920x720, 320x480 and 320x640 verify long totals/gains, glyph and raster bounds,
digit stability and two consecutive boards. Legend/Notes/tool reservations leave the board
and resources clear. Independent review found an overlapping discovery notice; its shared
legend slot and unacknowledged-queue recovery were reproduced, corrected and re-reviewed PASS.
Final graphics PlayMode passed 205/205. Exact dimensions, before/after locations and the
distinction between render-target checks and real-window owner smoke are in `Docs/Testing.md`.
No scene/prefab, domain, generation or save identity changed.

---

## `M7.8` - Integrated repair regression and owner smoke gate

**Status:** `Done` - 2026-11-12, owner-directed closeout on existing technical evidence.
Remaining manual visual/audio/live-window resize checks are accepted limitations for this
M7 closeout only and remain `Not run`; no new manual PASS is claimed. M7.21 and M7.26
are explicitly Deferred, with the atlas incident unresolved. M4.9/M6.6 are unchanged.
**Priority:** P0 milestone gate
**Related contract:** sections 18, 20 and 22.

**Rationale:** The reported defects cross frame, turn, overlay and board boundaries; isolated
tests alone can miss their combined production sequence.

**Current behavior:** This is a newly planned repair backlog. Prior milestone test counts do
not establish that any issue reported on 2026-10-28 is fixed.

**Expected outcome:** All M7 repairs have focused evidence and one production smoke sequence
covers the new opening and repeated board/day/overlay transitions, with an explicit owner verdict.

**Scope:** Regression coverage and triage, graphics/audio smoke, old-run/new-run/Continue
compatibility, representative generation safety and the complete issue-to-evidence matrix.
No implementation expansion outside the owning cards' closed scopes.

**Non-goals:** No new mechanic, substitute human results for M4.9/M6.6, approval of M8 content
or M10 inventory, fabricated reconstruction of screenshot #3, or portable replay dependency.

**Dependencies:** M7.1-M7.7 and the earlier human gates, unless a separate explicit owner
exception authorizes the repair work without declaring those gates complete.

**Allowed file area:** Relevant tests, Docs/Testing.md and this roadmap; a separate bounded defect
card owns any additional production correction. Do not create a success-report file by default.

**Closed write scope (2026-10-30):** `Assets/Tests/PlayMode/GameSessionLifecycleTests.cs`,
`Docs/Testing.md` and this roadmap. No production, scene/prefab, package, settings, generator,
save or protected-agent changes. The exact standalone SENTIS token exception remains ignored.

**Acceptance criteria:** No known P0/P1 regression remains in scope. Start -> warm-up Day ->
first completion -> first route choice -> later boards/days, with repeated legend/Notes use,
passes without flash, residue, white fill, blinking, duplicate labels or clipping. A step sounds
once and short; Food/Health gains survive the turn; board/HUD alignment is stable. The entry-trap
investigation has an honest outcome and passing declared safety regressions. Compatibility and
required scoped/full test gates pass; owner visual/audio smoke has an explicit Accept/Revise
outcome. Unperformed checks and unresolved original-seed evidence remain visible.

**Test plan:** Focused tests after each repair; final relevant EditMode and graphics PlayMode
regressions, required generation milestone, desktop/portrait/resize and animation parity smoke;
manual real-audio check and production opening through multiple boards/day boundaries. Record
actual results, not intended coverage, and use isolated storage for save/restart tests.

**Save and compatibility impact:** Verify the last supported saves and any M7.1/M7.6 migration
or legacy generation policy; profile knowledge and existing pinned addresses remain intact.

**Required handoff:** Issue -> reproduction -> owning fix -> test/smoke result matrix, honest
remaining limitations, actual owner verdict and brief dated milestone status.

**Technical checkpoint (2026-10-30):** The issue-to-evidence matrix and owner smoke procedure
are in `Docs/Testing.md`. The integrated real-command warm-up/Day-2/Notes/Continue case passed
with animations on/off, full EditMode passed 1247 plus the existing Explicit skip, graphics
PlayMode passed 206/206, and explicit 10k x2 passed with zero invalid/fallbacks and identical
fingerprint (34.81/34.55 s). Independent review passed this technical candidate, not the full
owner gate. No production correction was needed in this card. Owner verdict,
actual OS-window resize and listening remain Not run; the original screenshot seed/resources
are unrecovered. At this 2026-10-30 checkpoint, M7.8 and the milestone remained open,
as did M4.9/M6.6. The 2026-11-12 scoped closeout supersedes only the M7 acceptance status;
the earlier human gates and M8 prerequisites remain unchanged.

---

## `M7.9` - Three-to-five-board opening before the first route choice

**Status:** `Done` - 2026-11-04. Fixed three-board v2 opening implemented with staged supplies/threats and narrow one-board-save/history compatibility. Final EditMode 1258 passed plus the existing Explicit skip, graphics PlayMode 234/234 and 300-board repeated opening series passed with zero invalid/fallbacks; independent review PASS. Exact IDs, budgets and compatibility policy are in `Docs/Testing.md`; human acceptance remains M7.17.
**Priority:** P1 repair.
**Related contract:** Section 27.2 opening-length amendment and sections 7, 9, 18.
**Rationale:** Several small boards provide the requested warm-up before the first strategic choice, without becoming several travel days.
**Current behavior:** M7.1 publishes a single-segment automatic Day 1 opening; its old tests do not prove the new 3-5-board requirement.
**Expected outcome:** A fresh run completes 3-5 configured opening segments before first route choice; its first selected road still begins Day 2.
**Scope:** Choose/record a fixed count in range; version opening content and author bounded supply/threat progression with existing mechanics. Intermediate exits advance only a segment; the last arrives at forest.start and commits Day 1. Retain stable addressing, deterministic generation and checkpoint/retry rules. Record the exact old-content policy and reconcile section 27.2's implementation table after validation.
**Non-goals:** 3-5 opening days, early route modals, rerolled opening length, a tutorial engine, extra landmark/finale days or prepending the new opening to an existing run.
**Dependencies:** Accepted opening amendment and M7.1 travel/checkpoint implementation. The pending M7.8 owner verdict is not a prerequisite for this repair.
**Allowed file area:** Exact opening GameData/world/version selection, needed Session/Travel/World/persistence boundaries, focused lifecycle tests and owning documentation before Ready. No blanket scene/package/settings changes.
**Acceptance criteria:** No choice after board 1 or 2; exactly one choice after the configured final board within 3-5. New Game/fresh post-death runs use it; Continue preserves every supported segment/supply/day/intro boundary. Old one-board saves finish their pinned version without extra boards or duplicated rewards. Profile knowledge, free rejection and terminal ordering stay intact.
**Test plan:** EditMode intermediate/final exits, old/new content, death and save-failure/retry; real-scene PlayMode new run, every opening boundary, Continue and duplicate outcomes. Check new generation/supply safety and later mouse-free integrated opening smoke.
**Save and compatibility impact:** Preserve committed segment lists/IDs/seeds/resources. Version/migrate persisted content when needed; no profile reset, implicit mid-board save or Continue reroll/refill.
**Required evidence:** Exact count/day/address table, content/compatibility policy, focused results and real opening trace; human acceptance is M7.17.

---

## `M7.10` - Geographical left/right route choices

**Status:** `Done` - 2026-11-04. Authoritative direction ordering, stable clue/edge identity and keyboard-revealed horizontal alternatives implemented. Full graphics PlayMode 232/232 and final atlas checks 4/4 passed; independent review PASS after inertia/focus correction. Direction-to-position matrix and rendered/input evidence are in `Docs/Testing.md`; human acceptance remains M7.17.
**Priority:** P1 usability repair.
**Related contract:** Sections 7, 18.1 and 27.2.
**Rationale:** West on the left and east on the right should match geography, not incidental option enumeration.
**Current behavior:** The owner reports unintuitive left/right choices; verify graph directions and presentation before assigning a cause.
**Expected outcome:** A west/east pair renders west left and east right with matching keyboard focus/navigation order.
**Scope:** Read authoritative edge/world direction; consistently order/label options with non-color direction cues. Keep destination, hint and stable edge identity together. Define single, non-east/west and additional-alternative behavior without relabeling geography or leaking unknown topology.
**Non-goals:** Changing graph topology/IDs/travel costs, automatic route commitment, hidden-knowledge disclosure or a world editor.
**Dependencies:** Section 18.1 and current route-choice APIs; coordinate with M7.11 without mutual implementation dependencies.
**Allowed file area:** Exact RouteChoice/atlas presentation, read-only direction mapping and focused tests before Ready. Data mutation needs a separately scoped demonstrated defect.
**Acceptance criteria:** Permuting input still yields the same geographical order and correct committed edge. Left/right keys match positions; focus alone never commits. Single/extra/unknown/unavailable alternatives remain explicit and keyboard-accessible. Continue/reopen does not swap identities.
**Test plan:** Direction/permutation EditMode cases; graphics PlayMode positions, label/edge parity, keyboard/pointer confirmation and narrow single/multiple-choice layouts.
**Save and compatibility impact:** No schema/content-ID/travel-history change; displayed order is not route identity.
**Required evidence:** Direction-to-position matrix and actual rendered/input results.

---

## `M7.11` - Keyboard-complete menus and modal focus

**Status:** `Done` - 2026-11-03. Shared visible modal focus, keyboard navigation/activation/back/scrolling and lifecycle repairs; focused graphics PlayMode 34/34 passed and independent review PASS after corrections. Screen/action/key/owner matrix is in `Docs/Testing.md`; human integrated acceptance remains M7.17.
**Priority:** P1 accessibility/input repair.
**Related contract:** Section 18.1 keyboard-complete PC interaction.
**Rationale:** Mouse-only controls or lost focus can block an otherwise keyboard-playable run; coverage must include every current screen.
**Current behavior:** The owner could not discover keyboard route choice; some picker bindings already exist. Inventory missing navigation versus missing focus/feedback.
**Expected outcome:** Main, pause/settings, route choice, Notes/atlas, equipment decisions, terminal screens and every other current player-facing menu are fully keyboard-operable.
**Scope:** Inventory screens/actions/focus owners; repair visible initial focus, Tab/Shift+Tab, arrows, activation, scrolling, sliders/toggles and return focus. Skip disabled/hidden controls, expose actions without hover and use existing UI/input ownership. M7.12 owns targeting, M7.13 help; apply the same policy to both through their cards.
**Non-goals:** Deferred inventory activation, gamepad/rebinding, settings/save behavior changes or a UI-framework rewrite.
**Dependencies:** Section 18.1 and existing modal APIs. M7.10 owns geography; independent focus work does not wait for targeting/help implementation.
**Allowed file area:** Exact existing menu/pause/settings/atlas/Notes/equipment/focus components/tests before Ready. Name any required scene/prefab explicitly; no blanket asset/settings edits.
**Acceptance criteria:** Every current control is reachable, visibly focused, operable and escapable without a pointer. Reopen/replacement restores valid focus; disabled/scroll areas never trap it. Closing/activating a view leaks no movement, Wait, second confirmation or destructive input. Pointer results stay equivalent.
**Test plan:** Per-screen navigation/activation/cancel/scroll PlayMode tests; real mouse-free menu -> New Game/Continue -> pause/settings/Notes/atlas -> terminal smoke, including empty/disabled lists, focus recovery, resize and same-frame transitions.
**Save and compatibility impact:** Focus/drafts are transient; existing settings/route/profile mutations still require explicit current commands.
**Required evidence:** Complete screen/action/key/focus-owner matrix, exact tests and honest keyboard-only smoke results.

---

## `M7.12` - F interaction toggle, Q/E object selection and Space confirmation

**Status:** `Done` - 2026-11-03. F toggle, deterministic Q/E object selection, explicit per-object actions and single Space confirmation implemented. Full graphics PlayMode 221/221 passed; final picker/source checks after self-review corrections 40/40 passed. Independent review: Not run, invocation failed with `ProviderRequestError: Codex stream failed`; Lead self-review passed after repairing one-object action retention and stale-tool refresh. Policy is in `Docs/Testing.md`; idle rotation remains M7.18 and human acceptance remains M7.17.
**Priority:** P1 gameplay input repair.
**Related contract:** Sections 9, 10, 18.1 and existing M5 targeting/tool contracts.
**Rationale:** Working on an obstacle should not require clicking the side panel; selection/confirmation must be keyboard-complete and context-safe.
**Current behavior:** E opens the picker, some Tab/arrows cycle choices and Enter confirms; normal Space is Wait. The request concerns manual obstacle work, not attacks on zombies.
**Expected outcome:** F freely enters/leaves interaction mode instead of E. Inside it Q/E selects previous/next objects and Space confirms one action; idle walking Q/E belongs exclusively to M7.18 visual rotation.
**Scope:** Extend the shared picker/context with deterministic object ordering and visible selected-cell/action feedback. Multiple actions on one object remain explicitly keyboard-selectable, never silently chosen. F opens a draft from idle walking and toggles it closed without a command; Escape remains cancel. Migrate every active interaction-opening check from E to F, including normal-command suppression, so idle E rotates rather than opens a picker. Specify held/rapid F, zero/one/multiple objects and stale objects. Keep compatible arrow/Enter bindings and share the actual definitions with M7.13 and M7.18.
**Non-goals:** Direct zombie combat, new effects, a new resolver, cycling-to-confirm, free repeated actions or separate mouse/keyboard command paths.
**Dependencies:** Section 18.1 and current picker/controller gates; coordinate focus ownership with M7.11 without making either implementation wait on the other.
**Allowed file area:** Exact PcCommandSource, interaction/equipment picker, input-gate/binding definitions and focused tests before Ready. No AI/physics/generator/save/asset changes are implicit.
**Acceptance criteria:** Current movement, Wait, manual/tool interactions and equipment decisions are possible without a mouse. Browsing/cancel/F toggling are free; Space submits at most one validated command. E no longer opens interaction. Q/E selects objects without rotating in interaction; idle Q/E cannot select or submit. F cancels a nested draft without replacement/charge effects, confirm Space does not also Wait, and cancel Escape does not open pause. Stable selection survives valid refreshes, stale/unavailable options reject free, and paused/terminal/replaced boards accept nothing.
**Test plan:** Injected-key and real PlayMode F enter/exit, zero/one/multiple-object, multi-action, wraparound, nested replacement, stale/depleted, rapid/held and simultaneous-key, pause/cancel/disposal cases. Assert exact Resolve/turn/Food/charge/noise/enemy counts, pointer parity and no Q/E selection/rotation leakage.
**Save and compatibility impact:** Selection/bindings add no gameplay persistence; only accepted actions change existing save-boundary state.
**Required evidence:** Context/key transition table, command-count/cost results and mouse-free manual/tool selection smoke.

---

## `M7.13` - Illustrated keyboard Controls view

**Status:** `Done` - 2026-11-03. Runtime-derived keyboard diagram, context labels and keyboard-safe main/pause entry implemented. Full graphics PlayMode 229/229 passed; final Controls/focus checks after self-review corrections 20/20 passed. Independent review: Not run, invocation failed with `429 ProviderRequestError`; Lead self-review passed after correcting focus contrast and giving keypad Enter its own keycap. Render/context policy is in `Docs/Testing.md`; human integrated acceptance remains M7.17.
**Priority:** P1 discoverability.
**Related contract:** Sections 3.1 and 18.1; controls are basic information, not discoveries.
**Rationale:** Keyboard support needs discoverable bindings and visible mode differences, not experimentation to find a working key.
**Current behavior:** The owner requests a keyboard picture with functions; partial key handling is not a complete Controls screen.
**Expected outcome:** Main and pause menus offer a keyboard diagram with actual key/function labels, distinguishing movement, targeting and menu contexts.
**Scope:** Read real M7.11-M7.12/M7.18 binding definitions for highlights and labels: absolute WASD/arrows, normal Space Wait, F interaction toggle, idle Q/E free 90-degree left/right turns, interaction Q/E previous/next object and Space confirm, plus actual menu/Notes/atlas keys. Provide keyboard entry/back, safe focus return, legible text and responsive context views. Pair colors with labels/shapes; state clearly that visual turns cost no gameplay action.
**Non-goals:** Rebinding, puzzle-solution hints, knowledge-gated controls, a long forced tutorial or unimplemented-key documentation.
**Dependencies:** Section 18.1 and accepted implemented binding/context definitions from M7.11-M7.12 and M7.18; no parallel hard-coded map.
**Allowed file area:** Exact main/pause entries, bounded Controls view/presenter and shared binding metadata, necessary non-gameplay visuals and focused tests before Ready. Scene/prefab/asset paths must be named; no packages/settings edits.
**Acceptance criteria:** Both menus open/close Controls without mouse use or gameplay cost. Diagram/labels match F toggle, walking Q/E rotation versus interaction Q/E selection, and Space Wait versus confirmation. No label still presents E as interaction entry. Focus returns safely; desktop/narrow/resize and animations-off layouts do not clip/overlap labels or disclose hidden world knowledge.
**Test plan:** Binding/label coverage; graphics PlayMode entry/back/focus/input-leak and diagram/text readability on desktop/narrow layouts; real keyboard-only help smoke.
**Save and compatibility impact:** No gameplay/save state; viewing controls resolves no command or resource cost.
**Required evidence:** Binding/diagram parity, representative renders and actual keyboard entry/exit results.

---

## `M7.14` - Investigate and restore zombie attack feedback

**Status:** `Done` - accepted 2026-11-04 after focused and full validation plus independent review PASS. The owner explicitly moved listening and manual resource smoke to M7.17.
**Priority:** P1 regression investigation/repair.
**Related contract:** Sections 10, 11.3.1, 18 and ordered presentation.
**Rationale:** Health loss without a recognizable attack animation/sound obscures cause and makes predictable enemies feel broken.
**Current behavior:** The owner reports missing attack animation/audio; inspect real attack-result -> view/Animator/audio wiring and existing assets, not assumed domain damage defects.
**Expected outcome:** Zombie attacks have correctly timed visual/audio cues without changing damage, locked targets, misses or cadence.
**Scope:** Reproduce ordinary hit, fixed-cell miss and conditional-entry hit; repair only the proved missing event/view/Animator/clip/gate path. Reuse valid assets, distinguish swing/miss from hit-only cues and retain readable outcomes with animation/audio disabled. Fix named production references if necessary.
**Non-goals:** New attacks/damage/range/cadence, replanning, combat systems, gameplay mutations in animation callbacks or audio-driven turns.
**Dependencies:** Existing enemy/event/presentation APIs and a bounded reproduction/write scope before Ready; independent of new resource and keyboard effects.
**Allowed file area:** Exact attack presentation/audio adapters, registered enemy views and only proved necessary named Animator/controller/clip/prefab references, plus focused tests. No AI/rules/package/settings changes or broad art rebuild.
**Acceptance criteria:** One actual swing produces one cue; hit feedback matches damage, misses do not masquerade as hits, Wait/rest is silent of attacks and locked targets remain identifiable. Animation-off, replay recovery, disposal and board replacement neither repeat a cue nor damage. Respect audio settings/mute; domain outcomes remain unchanged.
**Test plan:** Production-reference graphics PlayMode hit/miss/conditional-hit/rest and recovery/lifecycle tests plus relevant domain regressions. Inspect missing references/scripts if assets change; perform an actual audible smoke, not a claim of heard sound from automated playback.
**Save and compatibility impact:** No schema/combat state change; presentation never owns saved damage or command effects.
**Required evidence:** Reproduction/root cause, exact reference changes, event/cue-count results and explicit listening/owner outcome.

**Implementation evidence (2026-11-04):** The production-prefab regression failed before repair: the resolved attack drew its outcome glyph but never entered `Enemy1Attack`. `Enemy` retained valid Animator/controller and three hit clips but no replay adapter. The ordered attack presenter now calls the view-only `IEnemyAttackView`; both existing enemy prefabs use their unchanged authored swing/override and play one owned hit cue for a hit only. Misses animate the same fixed-cell swing and retain the empty ring, without hit-only audio. Animations-off retains the recorded outcome and independently configured hit audio. Recovery, cancellation, disposal and board replacement stop owned cues without resolving another turn. No asset/reference, damage, target, cadence, save or package changes were needed.

**Validation:** Focused ordered presentation 30/30, full graphics PlayMode 236/236, and relevant Shambler/EnemyBatch EditMode 236/236 passed. Production-prefab tests cover both variants, both animation modes, hit/miss, actual non-silent clip samples, live mute, cancellation/recovery/disposal; real command tests cover hit, fixed-cell miss, conditional-entry hit and silent rest with rendered output. Automated playback is not a listening verdict. Owner listening and fresh-board manual smoke remain explicitly assigned to M7.17, not claimed here.

---

## `M7.15` - Restore berry-bush and carrot food presence

**Status:** `Done` - accepted 2026-11-04; final generation/regression gates and independent review PASS. Owner manual smoke remains assigned to M7.17.
**Priority:** P1 current-content repair.
**Related contract:** Sections 9, 18 and transitional O-003 food collection; M10 stays deferred.
**Rationale:** Familiar food varieties belong in the current survival experience rather than waiting for a bag or becoming only one generic icon.
**Current behavior:** The owner misses berries/carrots. Legacy Food/BushFood mappings remain; audit placement/catalog/view omissions or substitutions before claiming deliberate removal.
**Expected outcome:** Fresh ordinary gameplay can encounter recognizable berry-bush and carrot food and collect it correctly under current item rules.
**Scope:** Audit stable definitions, art/prefabs, active generation budgets/catalogs, supply manifests and collection mappings. Restore distinctions and record exact supply/reward values before Ready; reuse transitional automatic food unless a separate approved rule says otherwise. Version changed placement/configuration, preserve old pinned layouts and retain M7.5 gain feedback/current Food policy.
**Non-goals:** Bag/stacks/crafting/satiety, silent reward rebalance, regenerating saves, a mandatory food type or unique rules invented merely for different sprites.
**Dependencies:** Current item/reward/generation contracts and explicit mapping/supply values; no M10 dependency. Coordinate the separate medical family with M7.16.
**Allowed file area:** Exact item/catalog/config/blueprint/view adapters, named existing food assets, manifest validation and focused tests before Ready. No unrelated terrain/campaign/settings changes.
**Acceptance criteria:** Both varieties occur in controlled fixtures and representative new-config seed coverage, use intended art and grant authored rewards once before cost. Removal/occupancy/+X match domain results; rejection/reload/Continue do not duplicate committed rewards. Old layouts retain content/IDs; concrete supply, not icon variety alone, is validated.
**Test plan:** Catalog/manifest/reward EditMode tests, deterministic representative seeds and required validator/seed gates for changed configurations; real-view PlayMode collection/+Food for both, Continue and animations-off. No promise that every board contains both.
**Save and compatibility impact:** Preserve published identities/old generation versions, explicitly migrate changed persisted mappings. Do not change Food caps/costs or implement deferred satiety.
**Required evidence:** Content-to-art/effect/supply matrix, version policy, exact results and visible collected examples of both foods.

**Current content contract (2026-11-04):** The owner requires different fixed rewards, never rolled values or average-based compensation. New ordinary/4 food is berries `ordinary.berries` +5 (`Food2` prefab), food `legacy.food` +10 (`Food`), carrot `ordinary.carrot` +15 (`Carrot`) and soda `legacy.soda` +20 (`Soda`). The existing shared item-count supply remains 2-5, with opening stages 3-4/2-3/1-2; no individual type or total Food value is guaranteed. Each item grants its own fixed amount once, before the existing cost. Carrots are visible automatic food in new boards; old buried-cache rules and old `legacy.bush-food` +10 are unchanged. Fresh publication is ordinary/4, with versions 1-3 and imported legacy RNG kept pinned. No save schema, Food cap, action cost, prefab, scene or package changes.

**Focused evidence:** Production catalog regression reproduced missing `legacy.bush-food` before restoration. Fixed-reward/catalog/generation and world compatibility tests pass; production views show both existing foods, exact +5/+15 HUD gains and one removal in both animation modes, with free stale rejection and no reward after synchronization. Parameterized serialized Continue covers ordinary versions 1-4. Final EditMode 1269 passed plus one expected explicit milestone skip, graphics PlayMode 240/240, and the separately selected 10,000-seed gate twice passed. Both milestone passes have zero invalid boards/fallbacks and fingerprint `b2437f150de2c33dedc028efed2112a84e6d9fcb4a00a063f89e046fed3d382a`, taking 67.56/94.22 seconds. Independent review PASS. Owner visual/resource smoke remains in M7.17 by explicit approval.

---

## `M7.16` - Restore first-aid content and supported healing

**Status:** `Done` - accepted 2026-11-04; focused and full regression/generation gates plus independent review PASS. Owner fresh-board manual smoke remains assigned to M7.17.
**Priority:** P1 current-content repair.
**Related contract:** Sections 6, 9, 10 and 18; clarify the pre-M10 medical effect before Ready.
**Rationale:** A kit sprite without a working domain effect is not restoration; healing must use the same command/turn ownership as other resources.
**Current behavior:** Legacy Aid is mapped but healing was outside the earlier cutover scope. Verify active supply and interaction support rather than assuming old triggers are authoritative.
**Expected outcome:** First-aid appears on new ordinary boards and supports real keyboard-accessible healing in the current no-backpack game.
**Scope:** Confirm the current health maximum and decide heal amount, use/collection command, cost/noise, full-health availability/waste and supply before Ready. Record the accepted small pre-M10 medical contract, then implement stable item identity, legal healing, feedback and versioned supply through existing resolver/interaction boundaries. Keep Health distinct from Food and forbid trigger-owned resource mutation.
**Non-goals:** M10 bag/pockets/satiety/economy activation, implicit health-cap changes, revive/infinite aid, real-profile test writes or new combat rules.
**Dependencies:** Explicit medical-use decision and current state/item/resolver APIs. M7.11-M7.12 own keyboard integration; medical effect tests need not wait for their completion, but final keyboard smoke does.
**Allowed file area:** Exact item/health-effect/interaction/catalog/config/manifest/presentation adapters, named aid assets, isolated tests and owning medical-rule documentation before Ready. No broad state/scene rewrite.
**Acceptance criteria:** A concrete kit heals under the agreed amount/cap/full-health policy and is consumed at most once. Preview/rejection/stale decisions are free; accepted use applies one central turn/resource cost and enemy opportunity unless terminal ordering ends resolution. Health, removal/view/+Health and supply agree. Keyboard-only use works; terminal/recovery/Continue cannot duplicate committed healing outside the current rollback boundary.
**Test plan:** Partial/full/excess-health, invalid/stale, repeated-use, cost/terminal and isolated save/recovery cases; deterministic supply checks and relevant generation gates. Graphics PlayMode keyboard use, +Health, removal and audio/animation parity; owner smoke on a fresh board.
**Save and compatibility impact:** Retain health ownership/checkpoints and pinned old content; version new distribution. New persistent fields require migration; no profile reset or exact-turn resume.
**Required evidence:** Accepted healing/full-health/cost/noise policy, content/supply matrix, exact tests and actual mouse-free kit use.

**Accepted medical rule (2026-11-04):** The owner approved kit healing of up to 10, capped locally at 100 Health, conscious same-cell/adjacent use, no full-health waste, one Food cost, prototype interaction noise 4/2 and supply 0-1. The global legacy Health API stays unchanged. Exact stable `legacy.aid` / existing AidKit artwork maps to `use-first-aid`; HealthRestored reports actual applied healing after consumption, not a requested amount. Generic paid `interact` is excluded for kits. Movement/preview/rejection never heal. Ordinary/5 publishes a separate medical family without changing Food supply, and versions 1-4 keep their content/layouts. No bag, save schema, profile reset, new combat rule or authored medical audio clip is introduced; visible +Health feedback is identical in both animation modes.

**Focused evidence:** Partial/full/excess HP, stale/missing/replaced/distant targets, repeat use, free preview, one cost/noise and terminal ordering are tested through the resolver/controller. Production AidKit tests sample F/E/Space through the real picker at 95/100/120 HP, assert actual +5 HUD/removal versus free unavailable use, and verify synchronization and checkpoint rollback/serialized totals. Continue reconstructs ordinary versions 1-5. A deterministic 100-seed fixture observes both zero and one medical kit and checks manifest/identity separately from Food. Final EditMode 1290 passed plus one expected explicit milestone skip; graphics PlayMode 244/244; separate 10,000-seed gate twice passed with zero invalid boards/fallbacks, 38.89/37.66 seconds and identical fingerprint `3cde6d6f11a662369ab73d33a469d8f1ab23cb054dc21ac8aa756cbfb9e5efaa`. Existing noise tests now use neutral test interaction targets instead of relying on inert first aid, retaining their original cost/noise/enemy expectations. Independent review PASS. Owner fresh-board manual smoke remains in M7.17 by explicit approval.

---

## `M7.17` - Expanded keyboard, opening and resource acceptance gate

**Status:** `Done` - 2026-11-12, owner-directed closeout with M7.21/M7.26 Deferred.
Existing repair validation and independent review are retained. Unperformed manual checks
remain accepted limitations, not newly observed results; the atlas incident is not fixed.
**Historical owner smoke (2026-11-05):** Completed the whole game using only the keyboard,
but reported menu/help, resource artwork, facing, medical feedback, route-key, footstep,
terminal-flow and atlas-source issues. Repairs and deferred items are tracked in M7.19-M7.21
and M8.5. Keyboard completion is positive evidence, not acceptance of the visual/audio gate.
**Owner retest (2026-11-11):** Menu, Controls, opening, interaction selection and existing audio
were reported working. The legend opens correctly and its current content fits, so scrolling
is not applicable at that size. Resource pickup works; route-resource knowledge is still
the deferred M8.3/M8.4 scope. The owner could not reliably identify route destinations from
option names and found active-button highlighting too subtle; M7.25 owns that bounded repair.
Continue worked for the earlier active save; its absence after Destination reached is expected
Won finalization, not a completed-atlas restriction. No save/Continue change is authorized here.
At that checkpoint, Revise was retained pending route-readability retest and an explicit
owner verdict. Unreported medical, portrait, terminal-reader or specific checkpoint checks
are not inferred from the general observations; the 2026-11-12 closeout retains those gaps.
**Additional owner report (2026-11-11):** The atlas did not appear after the third opening
board. M7.26 tracks this unresolved incident; successful automated route-choice state checks
and M7.25's earlier results do not prove that the reported presentation failure is fixed.
**Priority:** P0 follow-up release gate.
**Related contract:** Sections 18.1, 27.2 and accepted current food/medical rules; original M7.8 obligations remain.
**Rationale:** Input contexts, route order, attack cues and resource content must work together in the real opening/travel loop, not just isolated fixtures.
**Current behavior:** M7.8 has technical evidence but no owner verdict; its original one-board checks do not cover the new requirements.
**Expected outcome:** Expanded M7 evidence and an explicit owner verdict precede stones and new slice content.
**Scope:** Extend the issue matrix for M7.9-M7.16 and M7.18 and preserve old checks. Run keyboard-only main/help/new-run -> 3-5 opening boards -> route choice -> free visual turns -> F interaction/Q/E object selection/Space confirmation -> later movement/tool selection -> pause/settings/Notes/atlas. Include berry/carrot collection, medical healing, actual zombie attack and supported Continue. Controlled fixtures may supplement the run; don't claim one random run guarantees all content.
**Non-goals:** Changing current Radio Tower content, new combat, editor/stones/M8/M10 activation, fabricated screenshot diagnoses or substituting this smoke for M4.9/M6.6 humans.
**Dependencies:** `M7.9`-`M7.16` and `M7.18`, original M7.1-M7.7 evidence and M7.8 original checks/verdict. M7.18 is a prerequisite despite its later number; repairs do not wait for final acceptance. Closure accounts for M7.8 and M7.17 without circular implementation dependencies.
**Allowed file area:** Exact focused integration/lifecycle/input tests, `Docs/Testing.md` and this roadmap before Ready. Production defects return to their bounded owning card, not an unrestricted gate refactor.
**Acceptance criteria:** Every current menu/action is in the keyboard matrix; the smoke needs no mouse or leaked/duplicate commands. First choice follows 3-5 boards in one day, west/east match navigation, and Controls agree with F/Q/E/Space in each mode. Repeated idle turns leave authoritative gameplay unchanged and never alter action targets or locked intents. Verify real attack cues and recognizable food/aid, not configuration alone. Original transition/HUD/safety/footstep/+X checks stay green. Owner keyboard/visual/audio Accept/Revise is explicit; missing required checks stay Not run/blocked.
**Test plan:** Focused tests per repair; final relevant EditMode/graphics PlayMode integration and required changed-content seed gates; desktop/narrow/resize and animations-off cases. Actual listening and mouse-free owner smoke, isolated save testing and disclosed limitations; no replay prerequisite.
**Save and compatibility impact:** Old one-board and new multi-board openings, pinned later legs, consumables and failed checkpoint retry preserve profile, resource uniqueness and day/segment identity.
**Required evidence:** Complete issue/menu/action-to-test matrix, exact tests/compatibility results, unresolved issues and dated owner verdict; no separate success report by default.

---

## `M7.18` - Free 90-degree visual turns in idle walking mode

**Status:** `Done` - 2026-11-03. Presentation-only quarter-turns and idle/context/lifecycle gates implemented; full graphics PlayMode 225/225 and focused state/render checks 3/3 passed. Independent review PASS, including actual Git scope evidence. Authored North pose, movement-preserved facing and chord policy are in `Docs/Testing.md`; human integrated acceptance remains M7.17.
**Owner correction (2026-11-05):** Planar rotation of the existing sprite was rejected during
smoke. M7.19 replaces only that rendering policy with Q=left/E=right horizontal mirroring;
all free-action, input-gate and state invariants remain. M7.21 owns proper directional art.
**Priority:** P1 requested input behavior within the keyboard follow-up.
**Related contract:** Section 18.1 contextual input and free cosmetic facing; existing grid/turn/intent invariants.
**Rationale:** A harmless, responsive visual action lets players turn the character while thinking without spending a tactical opportunity or accidentally selecting an interaction.
**Current behavior:** Movement is absolute on the grid; E currently enters the picker. The approved plan moves entry to F and reserves walking-mode Q/E for visual left/right quarter-turns.
**Expected outcome:** Each admitted Q press turns visual facing left by 90 degrees; E turns it right by 90 degrees, only while the board is idle in walking mode. Four equal turns return to the original orientation, with no gameplay action.
**Scope:** Add presentation-owned cardinal visual facing through the shared input context and existing player view. Specify initial pose and whether later movement updates or preserves this visual facing before Ready, retaining absolute WASD/arrows in either case. Reuse existing art/animation when suitable and name any required visual asset scope; do not rotate the grid, authoritative actor root or gameplay colliders. Use key-down edges rather than frame-dependent auto-spin; define simultaneous movement/turn, Q+E and held-key handling explicitly without an extra gameplay command. Respect the animation/modal gate and communicate bindings to M7.13.
**Non-goals:** Gameplay-facing state, relative/tank movement, directional attacks, cones/stealth/detection changes, a TurnCommand, Wait substitution, noise, resource costs or new persistence.
**Dependencies:** Section 18.1 and M7.12's accepted F/Q/E context definitions; no dependency on Controls or M7.17. Exact visual-pose/input decisions and write scope before Ready.
**Allowed file area:** Exact presentation input-context/binding and player-visual components, narrowly named existing sprite/Animator references only if needed, plus focused input/PlayMode tests. No domain AI/resolver/state/save/generator changes or blanket scene/settings edits.
**Acceptance criteria:** Q/E has the correct opposite quarter-turn directions and visible four-step wraparound. Repeated isolated turns make zero resolver calls and preserve position, turn number, resources/charges, noise/emission sequence/lifetimes, RNG and retained enemy plans. Interaction Q/E cycles objects without turning; menus, pause, replay, terminal/disposed/replaced boards do not rotate. Movement remains absolute and later replay cannot apply an input twice. Visual facing may reset on board reconstruction; it cannot change target availability or hints.
**Test plan:** Focused injected-key context/direction/wraparound/repetition/chord/hold tests and graphics PlayMode visible orientation, F enter/leave, keyboard help parity and modal/animation/disposal cases. Compare authoritative state before/after repeated turns, assert zero Resolve/enemy-phase calls and verify normal Move/Wait costs still occur exactly once.
**Save and compatibility impact:** Cosmetic orientation is not part of BoardState/RunState, saves, gameplay RNG or deterministic command results. No schema/checkpoint change or promise of restoring the same visual facing on Continue.
**Required evidence:** Context/key and pose/movement policy, visible 90-degree/four-turn checks, exact no-gameplay-effect assertions and integrated owner smoke in M7.17.

## `M7.19` - Bounded owner-smoke usability repairs

**Status:** `Done` - 2026-11-05. Bounded usability repairs accepted after final graphics
PlayMode 248/248 and independent review PASS, including recheck of modal-host lifetime and
visible scroll focus. Owner retest remains M7.17 Revise; the two explicitly outstanding
noise/source issues below are not claimed resolved.
**Priority:** P0 repairs before repeating M7.17.
**Related contract:** Sections 18.1, 19 and 26; owner smoke corrections dated 2026-11-05.
**Scope:** Remove the intrusive focus frame while retaining selection tint and keyboard ownership;
match Controls hover to the existing menu, center its modal independently of the host panel and
keep the last binding scroll-reachable. Render ordinary berries on a cosmetic bush without
adding a blocking obstacle. Replace planar Q/E rotation with left/right mirroring. Explain
full-Health first-aid rejection. Support literal A/S route navigation plus W/D aliases. Restore
full authored footstep audio with mute/cancel/recovery ownership. Finalize the explicit world
goal through the existing Won lifecycle and expose existing Restart/Menu actions.
The completed atlas stays visible behind a responsive terminal action bar; that transient bar
is removed on menu/new-run transitions. Save failures remain retryable without replaying rewards.
**Closed write scope:** Nine owning production scripts (BoardManager, GameManager, PlayerScript,
BoardEventPresenter, InteractionPresenter, KeyboardControlsView, KeyboardMenuFocus, PcInputBindings,
PlayerVisualFacing); six existing PlayMode test files (AtlasScreenTests, AxePresentationTests,
BoardRuntimeStartupTests, GameSessionLifecycleTests, PauseMenuTests, PlayModeInfrastructureTests);
this roadmap, GameDesignContract and Testing. No scene/prefab/GUID/settings/package changes.
**Acceptance criteria:** Color-based focus and pointer hover remain visible; Controls is centered
and its final Interaction row reachable at desktop/narrow sizes; berries retain +5 Food and
walkability; free facing preserves domain snapshots/noise/plans; full-health aid rejection is
readable and free; A/S/W/D browse without choosing a route or consuming resources; authored
audio is not cut at 100 ms or movement completion; victory offers keyboard menu/new-run actions
and preserves profile knowledge and exactly-once completion statistics.
**Validation:** Focused owner-fixture tests followed by final graphics PlayMode regression,
fresh report identity/count/failure checks, scope inspection and independent review.
**Outstanding smoke issues:** The owner distinguishes domain step-noise persistence from audio;
the requested lifetime needs clarification before changing Noise/Listener semantics. Axe-source
markers require the already planned M8.5 discovery/profile/atlas feature, not a decorative icon.
Neither issue is silently accepted or claimed fixed. M7.17 remains Revise pending owner retest.
**Save impact:** Existing lifecycle finalizes Won, saves profile and deletes only the ended run;
Restart uses the existing new-run policy. No schema, profile reset or replay architecture.

---

## `M7.20` - Redesign the manual Controls presentation

**Status:** `Done` - 2026-11-12, owner-directed closeout on the existing technical PASS.
Desktop/narrow owner inspection remains `Not run`, accepted as a closeout limitation rather
than a new visual verdict. The three existing contexts now pair a stationary keyboard
diagram with an independently scrollable, selectable binding list. Focused graphics/input
checks passed 21/21 and final full live graphics PlayMode passed 252/252. Independent
review found and corrected intercepted wheel/drag events; focused revalidation passed
21/21 and final full live revalidation passed 252/252. Independent review recheck and
technical acceptance passed; no additional owner desktop/narrow inspection is claimed.
**Priority:** P2.
**Scope:** Revisit manual layout, diagram, context grouping, navigation and desktop/narrow
readability as a coherent design. Agree the design before production asset/layout changes.
**Non-goals:** New gameplay bindings, rule discoveries, inventory activation or changing input ownership.
**Acceptance criteria:** Runtime-derived bindings, complete reachable context lists, readable
layout without clipping, mouse/keyboard parity and safe focus return in main and pause menus.
**Validation:** Graphics PlayMode layout/context/lifecycle tests and owner desktop/narrow inspection.
**Closed write scope (2026-11-11):**
Assets/Scripts/Presentation/Runtime/KeyboardControlsView.cs;
Assets/Tests/PlayMode/PauseMenuTests.cs; Docs/Testing.md and this roadmap. Reuse the existing
main-menu rendered Controls regression without changing it. No new assets, bindings, scene,
prefab, domain, save, package, project settings or agent-configuration changes.
**Design:** Retain Walking, Interaction and Menus as the existing tabs and their runtime
binding source. Keep the illustrated keys visible while the action list scrolls; pointer
and keyboard selection highlight the corresponding keys and a marked action row. Desktop
uses adjacent diagram/list columns; narrow layouts stack them. Reflow preserves row/key
instances, keyboard focus and visibility instead of recreating controls on resize.

---

## `M7.21` - Proper directional player sprites and animations

**Status:** `Deferred` - 2026-11-12, explicitly postponed by the owner while closing the
remaining M7 scope. Directional art is not implemented or accepted; Q/E horizontal mirroring
remains the interim behavior. Resume only under a later scoped authorization and approved art.
**Priority:** P2.
**Scope:** Agree directional artwork/animation requirements and implement a presentation-owned
facing view that looks into the intended direction rather than rotating a flat sprite. Preserve
absolute movement, the shared input contexts, animation ownership and the free cosmetic contract.
**Non-goals:** Gameplay-facing, relative movement, directional damage/detection, turn costs or saved orientation.
**Acceptance criteria:** Approved art makes direction legible during idle/movement/action animation;
Q/E never rotates the image in the screen plane or mutates domain state, noise, targets or enemy plans.
**Validation:** Direction/context/lifecycle tests, rendered desktop/narrow evidence and owner visual acceptance.

---

## `M7.22` - Guarded berries, corrected route keys and one-turn step noise

**Status:** `Done` - 2026-11-06. Blocking berry bushes, corrected A/D navigation and one-turn
movement noise implemented. Full EditMode 1301 passed plus one expected Explicit skip,
graphics PlayMode 250/250 and the repeated 10,000-seed gate passed; independent review PASS.
Owner acceptance remains the M7.17 retest; M8.5 retains its existing order.
**Priority:** P0 before repeating M7.17.
**Related contract:** Sections 12, 18.1 and 26.1.
**Scope:** Fresh ordinary/6 berries occupy an existing blocking clearable bush; collection is
impossible before clearing and still grants +5 Food once on entry afterwards. Manual/axe rules,
obstacle counts and required exit reachability remain unchanged. Navigation uses A/D and arrows,
not W/S; ordinary board movement stays WASD. Movement noise is active only in its emitting turn
and expires before the next accepted enemy phase; interaction/tool lifetimes and audio stay unchanged.
**Closed write scope:** BoardManager; OrdinaryBoardGenerator, BoardGenerationPipeline,
BoardValidator and OrdinaryBoardContent; BoardAddressFactory and RouteTravelService;
ActionNoiseProfile and TurnResolver; KeyboardMenuFocus and PcInputBindings; prototype-world.json;
existing OrdinaryBoardGeneratorTests, NoiseTurnTests, RouteLegTests, WorldDefinitionTests,
AtlasScreenTests, BoardRuntimeStartupTests, GameSessionLifecycleTests and NoisePresentationTests; GameDesignContract,
BoardGeneration, Testing and this roadmap. No new asset, prefab, scene, settings, package or agent files.
**Acceptance criteria:** Berries require a domain obstacle, reachable approach and real clearing;
blocked entry/preview is free and cannot award food. The independent validator rejects unguarded
ordinary/6 berries, including fallback outputs. A/D selects predictably while W/S does nothing
in menus/routes. A step cannot persist into the next accepted enemy phase, but rejected input
does not age it; interaction/tool noise remains unchanged. Saved ordinary/1-5 and legacy legs
retain addresses, seeds and layouts against the new publication. No real-profile reset.
**Validation:** Focused domain, publication, keyboard and graphics tests; final EditMode and
PlayMode regression; representative repeated seeds and the existing explicit 10,000-seed gate;
independent review after the mechanical checks.
**Owner ordering decision (2026-11-06):** M8.5 remains in its current order with its dependencies.
Missing tool-source markers are deferred by that explicit decision, not an authorization to
implement them now or a new prerequisite for this repair. M7.17 still needs the owner retest.
**Save impact:** Publish ordinary/6 for new segments; reconstruct saved versions 1-5 unchanged.
No DTO/schema change, profile erasure or inventory activation.

---

## `M7.23` - Shared atlas, inspection and keyboard follow-up

**Status:** `Done` - accepted 2026-11-10. Shared atlas, keyboard access and board-scoped
discovery feedback implemented. Reviewer terminal focus/final-atlas/death-popup findings
corrected; lifecycle 40/40 and final graphics PlayMode 250/250 passed with fresh XML.
Independent recheck PASS. M7.17 remains Revise pending the owner's retest.
**Priority:** P0 before repeating M7.17.
**Related contract:** Sections 7, 13.4 and 18.1; explicit owner decision on 2026-11-09.
**Scope:** W/S supplement A/D, arrows and Tab in menus; WASD also navigates contextual
objects/actions. L opens/closes the intent legend with keyboard scrolling. Selected contextual
options and board markers share the authored menu color without removing their shape/number cues.
Replace the standalone Field Notes reader with the existing atlas. Every known node/road is
inspectable by mouse/keyboard and its filtered details appear in the former MAP KEY area;
recorded system facts remain readable there. Clear transient observation popups at board
boundaries without erasing durable facts. Preserve explicit legal route confirmation.
**Closed write scope:** GameManager; AtlasScreenController; EnemyIntentLegend;
FieldNotesPresenter (profile access/feedback only), InteractionPresenter, KeyboardMenuFocus,
PcCommandSource, PcInputBindings and PlayerVisualFacing; existing AtlasScreenTests,
AxePresentationTests, EnemyIntentPresentationTests, FieldNotesPresentationTests,
GameSessionLifecycleTests, OrderedBoardPresentationTests and PlayModeInfrastructureTests;
GameDesignContract, Testing and this roadmap. No asset, scene, prefab, package, settings or
agent-configuration changes; only the known Unity-generated SENTIS token exception applies.
**Acceptance criteria:** All requested keys are effective and modal-safe; selection, legend
inspection and atlas reading are free and never replay gameplay input. Known historical and
current map objects are reachable without revealing unknown content or automatically travelling.
Facts survive death/new run and remain spoiler-safe; only New Game replaces the profile.
An old board's discovery popup cannot reappear on the atlas or a later board. Desktop and
320x480 layout remain readable, scrollable and nonblank, preserving the selected fact on resize.
**Non-goals:** Miss audio (M7.24), Controls redesign (M7.20), directional art (M7.21), route
resource collection/statistics (M8.3/M8.4), tool-source discovery (M8.5), migration or human-gate closure.
**Validation:** Focused key/render/lifecycle tests; final graphics PlayMode with fresh XML,
expected test identities and counts; scoped diff/integrity check; independent review after
the mechanical gate. Owner physical-key/visual acceptance remains the M7.17 retest.
**Save impact:** No schema, ID, profile reset, resource sample or route-travel change.
**Historical clarification:** M7.22's W/S exclusion remains its dated evidence, not the current
menu contract after the owner's additional-alias decision.

---

## `M7.24` - Audible zombie attack miss

**Status:** `Done` - 2026-11-12, owner-directed closeout on the existing technical PASS.
Distinct presentation-owned miss audio is implemented with the existing authored enemy clip;
focused graphics PlayMode passed 30/30 and final full live graphics PlayMode passed 252/252.
Independent technical review passed. Owner listening remains `Not run`, accepted as a
limitation for this closeout only; automated playback is not an audible acceptance verdict.
**Priority:** P2.
**Scope:** Add a recognizable miss cue to the actual executed zombie attack miss path,
using approved/authored audio and the existing presentation-owned attack/audio lifetime.
Keep hit and miss distinguishable without relying only on color. Preserve the existing
animation-off audio policy unless the owner explicitly revises it.
**Acceptance criteria:** A completed miss plays its cue once; hit, rest, preview and rejected
commands cannot play it. Mute, interruption, recovery, deactivation and disposal do not leak,
duplicate or strand playback. Audio never changes damage, target/intent, turn costs or RNG.
**Validation:** Focused hit/miss/cancellation/mute PlayMode checks with non-silent samples,
both presentation modes and an owner listening verdict.
**Closed write scope (2026-11-11):** Assets/Scripts/Enemy.cs;
Assets/Scripts/Presentation/Runtime/EnemyAttackPresenter.cs; Assets/Prefabs/Enemy1.prefab;
Assets/Prefabs/Enemy2.prefab; Assets/Tests/PlayMode/OrderedBoardPresentationTests.cs;
Docs/Testing.md and this roadmap. Existing audio assets, imports and metadata are unchanged.
**Non-goals:** New combat rules, mechanical noise, sprite redesign or save changes.
**Save impact:** None.

---

## `M7.25` - Readable route focus and destination preview

**Status:** `Done` - accepted 2026-11-11. Requested during the M7.17 owner retest; focused
atlas regression and desktop/portrait render checks passed 4/4. Initial full PlayMode was
249/250 because the unchanged legend test required exact ScrollRect zero after End and
received -1.18285186E-07; the isolated unchanged test reproduced the failure. The owner
approved extending the scope to that test on 2026-11-11. Both Home/End endpoint assertions
now use a 1e-6 normalized-position tolerance, retaining the overflow and input assertions;
the focused legend check passed 1/1 with fresh XML. No production legend or filter change.
The final full graphics PlayMode rerun passed 250/250 with fresh XML, zero failures/skips
and the expected atlas/legend/terminal test identities. Independent review PASS; M7.17
remains Revise pending the owner's route-readability retest and explicit verdict.
**Priority:** P0 before the route-readability retest.
**Related contract:** Sections 6.5, 7.6 and 18.1.
**Scope:** Strong selected-button background/text contrast, outline and a non-color mark;
keyboard and pointer-hover parity; highlight the previewed known road and destination, reveal
the target in the map viewport, and optionally pulse its frame without resizing content.
Static animation-off cues remain equally informative. Record the owner's smoke observations
and clarify the existing Won/Continue rule without changing saves or terminal behavior.
**Closed write scope:** Assets/Scripts/Presentation/Atlas/AtlasScreenController.cs;
Assets/Tests/PlayMode/AtlasScreenTests.cs; Docs/GameDesignContract.md, Docs/Testing.md and this
roadmap. Owner-approved extension (2026-11-11):
Assets/Tests/PlayMode/EnemyIntentPresentationTests.cs, only the two numerical endpoint assertions.
No new assets, scenes, prefabs, packages, settings, agent configuration or domain changes.
**Acceptance criteria:** Focus cannot be confused with an inactive option. The selected button,
known road and correct directed destination agree when moving by keyboard or pointer; the
current position and other destinations remain distinguishable. Inspection/hover is free,
does not save, reveal hidden topology or travel, and confirmation retains the original edge ID.
Selection changes, closure, rebuild and disable clean up prior cues. Both desktop and 320x480
render nonblank readable controls, fixed dimensions and the correctly framed destination,
with a clear animation-off state and an optional slow pulse.
**Non-goals:** Continue after Won, post-victory exploration, save migration/profile reset,
M8.3/M8.4 resource knowledge, M8.5 sources, M7.24 miss audio or closing the M7.17 human gate.
**Validation:** Red/green route-selection regression; focused atlas input/render tests and
relevant final PlayMode regression with fresh XML, scope integrity and independent review.
**Save impact:** None. Continue remains restricted to active valid saved runs.

---

## `M7.26` - Atlas missing after the third opening board

**Status:** `Deferred` - 2026-11-12, explicitly postponed by the owner while closing the
remaining M7 scope. The incident remains unresolved; no production cause or repair is confirmed.
**Historical investigation (2026-11-11):** The owner reported no atlas after the
third opening board, but PlayMode had already ended before inspection. No production cause
or repair is confirmed. The saved run had completed the opening, reached `forest.start`,
and had no active leg; its progress was not lost. Continue on an isolated external copy
displayed the actual atlas with four known places, three roads, two choices and route focus.
**Priority:** P0 defect severity retained; scheduling is Deferred by the owner's decision.
**Related contract:** The route-leg loop in section 2 and atlas/input ownership in sections
7.6 and 18.1. The final segment must open the atlas without implicitly choosing a route.
**Closed investigation write scope:** Assets/Tests/PlayMode/GameSessionLifecycleTests.cs,
Docs/Testing.md and this roadmap. No production, scene, prefab, package, settings or save
format changes are made. Tests use isolated temporary saves; the original files are read-only.
**Evidence:** The existing boundary regression now requires the actual atlas to remain present
and open only after the third board. A production-menu regression traverses all three generated
boards through player commands, checks visible selected-route pixels, legal choices and focus,
then resumes the arrived checkpoint through Continue. Both animation variants pass. The
incident remains unresolved despite those results; they cover the tested paths, not the lost
manual state. Validation details are in Docs/Testing.md.
The final owning-fixture run passed 42/42 with fresh XML and all three atlas probes; original
save fingerprints were unchanged after the isolated smoke. This does not close the incident.
**Acceptance criteria:** Capture or reproduce the failed state, identify its owning control
path, add a regression that fails for that cause, apply a minimal verified repair, and repeat
the owner's affected transition. Missing live evidence is a blocker, not a passing gate.
**Next discriminating evidence:** Leave PlayMode running if the atlas fails again, preserving
the scene, atlas instance/visibility, route-choice state, current selection and fresh console.
Do not reset the profile or start a new game to collect this evidence. These are the resume
criteria for the deferred incident; the owner-directed M7.17 closeout does not repair it.

---

### M7 gate

**Status:** `Done` - 2026-11-12, owner-directed acceptance of the remaining M7 scope with
two explicit deferrals and retained validation limitations, not an unconditional release PASS.

M7.1-M7.20 and M7.22-M7.25 are Done. M7.21 and M7.26 are Deferred; neither is represented
as implemented or fixed. Historical technical results and independent reviews remain valid
for their tested candidates. The final Controls candidate's live graphics PlayMode passed
252/252 after the wheel/drag correction; this closeout adds no runtime or content changes.

The owner's instruction closes the remaining M7 acceptance records with manual listening,
desktop/narrow inspection, OS-window resize and unreported smoke checks retained as
`Not run` and accepted limitations. It does not manufacture a manual, participant or new
test result. Interim mirroring and the unresolved P0 missing-atlas incident remain explicit
follow-up risks. M7.26 must resume from captured failed state or a deterministic reproducer,
not from the assumption that passing isolated atlas probes repaired the reported failure.

The separate M4.9/M6.6 acceptance records are unchanged by this task. Stones, authoring
tools, M8 and M10 keep their own dependencies and are not started or otherwise authorized
by this M7 closeout.

Documentation status, local-link, scope and limitation checks passed; independent closeout
review passed on 2026-11-12. No runtime change or new Unity/manual test result is claimed.

---

# M8 — Dziesięciodniowy vertical slice

---

## `M8.1` — Rozszerzenie stałego grafu do około 10 dni

**Status:** `Planned`  
**Priorytet:** P1  
**Powiązany kontrakt:** sections 5, 7.1, 8, 19, 20, and 27.2.

**Rationale:** Dopiero pozytywny wynik pięciodniowego atlasu uzasadnia podwojenie contentu. Stały graf utrzymuje wartość trwałej wiedzy i pozwala zaprojektować pacing do finału.

**Obecne zachowanie:** A fresh run through the current prototype reaches Radio Tower, its current goal, on Day 6 including the opening leg.

**Oczekiwany rezultat:** The validated graph has about ten edge-based days, multiple routes, a landmark around day five, reconnections, reusable information, and a final node. Every edge authors a positive ordered segment list; shorter and longer routes coexist and five boards is only an initial target.

**Zakres:** Expand world data, stable node/edge/segment IDs, route display names independent of IDs, variable route lengths, hint placeholders, difficulty and supply budgets, and migrations/aliases only where necessary. Define route-to-biome references for M8.2; several routes may share a biome. The pacing table counts boards, expected turns, and estimated minutes in addition to days. Bulk authored segment content uses the accepted M6.9/M6.10 adapters, not a route-wide pool; unrelated graph/pacing work is not blocked by the editor.

**Non-goals:** Bez kampanii 20–40 dni, losowego makrografu, obowiązku odwiedzenia wszystkiego i procentu ukończenia.

**Zależności:** Completed M2, M3 gate including `M3.11`–`M3.12`, and M6 gate. On 2026-12-09, the owner confirmed that the accepted M2 atlas prototype satisfies the atlas prerequisite for M8.1. No separate retrospective `M2.8` playtest verdict is required or claimed.

**Dozwolony obszar plików:** GameData/World, validator tests, docs diagram.

**Kryteria akceptacji:** All mandatory goals are reachable; meaningful route choices include different positive segment counts; first victory does not require a complete atlas; at least one observed route choice in a later run uses atlas knowledge from a previous run; the expected full-run board/turn/minute budget is explicitly reviewed rather than inferred from ten days.

**Plan testów:** Validate the graph, enumerate routes, verify save ID compatibility, review pacing, and observe a route choice across two runs of the expanded graph.

**Wpływ na save i kompatybilność:** Stare discovery IDs pozostają prawidłowe; usunięte ID wymagają aliasu lub kontrolowanej migracji.

**Wymagany handoff:** Ten-day edge graph with route display names/stable IDs and biome references, stable segment registry, pacing table with segment/turn/minute totals, and rationale for every branch.

### Content preparation before owner authoring - 2026-12-09

Prepare reusable content and verify that it can be composed in the authoring tools before the owner builds the expedition. The owner will lay out the world graph, choose and connect routes, and create and assign the actual campaign boards. Use existing sandbox fixtures or detached test boards to exercise building blocks; do not create substitute campaign layouts or repeat the accepted M8.1b usability trial.

Prepare biome palettes, compatible generated and authored content, and route-level biome selection under M8.2 using detached fixtures before the campaign graph exists. Prepare place and route archetypes and truthful hints under M8.3 once their source rules are supported. Existing ordinary content and atlas observations remain usable; do not add a new mechanic or a balance guarantee just to fill a palette. Preserve the published prototype and its stable IDs. The handoff is an inventory of supported building blocks and their constraints, with evidence that they work in authoring and sandbox play. M8.1 campaign acceptance, publication and the finale keep their separate gates.

The Board Editor supports painting one existing ground stone at a time on shared boards. It saves the existing `stones` resource binding and uses the ordinary ground pickup in isolated play.

Shared boards can paint Listener actors and test their existing noise response in isolated play. `Check board` verifies an exit only after replaying it through the real turn controller. When replay cannot verify an exit on a Listener variant, the editor reports `Manual check required`; `Play selected variant` needs explicit confirmation. The bounded solver does not search Listener behavior. The legacy landmark palette and ordinary generator are unchanged.

Shared boards also support `Shovel`, `Buried cache`, and `Diggable ground`. The shovel is an ordinary ground tool with finite charges, the buried reward stays hidden until excavation, and the terrain uses the existing temporary pit rules. Sandbox play uses the existing on-board labels; no new art is required. The resource panel counts shovel charges and conditional cache rewards. The same manual-check fallback applies when these mechanics prevent bounded search and direct replay does not verify an exit.

The owner requested simple appearance placeholders before supplying original sprites. Shared boards can paint Snow, Desert, Swamp, and Asphalt as variants of ordinary walkable floor. The palette and sandbox recolor existing floor sprites in memory; no original art, generated layouts, published world, movement rules, or player save schemas change. These are terrain brushes, not route-level biome definitions or acceptance of M8.2. Focused Unity checks cover save/reopen, palette access at wide and narrow sizes, render colors, and normal movement cost in sandbox play. The existing stone rules and strict legacy landmark palette remain unchanged.

The Route Sketch Editor can select Forest or Cold zone for each directed road. The choice is draft metadata, not a generator setting or a published biome definition. Targeting a segment from a saved or reopened sketch shows that road's choice in the Board Editor. Roads without an explicit choice show `Not selected`; an ordinary world publication still shows the destination biome separately. Sketches without biome choices retain format 1; choices are stored in format 2 without changing exact assignment identities. Gameplay rules and M8.2 acceptance remain separate.

**Sandbox snow (2026-12-10).** A sketch road marked Cold zone covers ordinary floor on generated and shared boards in snow, both visually and for footstep propagation. Explicit floor types and legacy landmarks retain their terrain. The road setting is frozen for the launch; it does not change board data, traversal costs, seeds, or the published world.

**Board canvas preview.** The Board Editor shows the same snow appearance for ordinary floor while targeting a Cold zone road. The canvas marks the preview as Snow; the palette, tile inspector, and saved template retain their actual content IDs.

The [expedition authoring quick reference](BoardGeneration.md#expedition-authoring-quick-reference) lists the available building blocks, draft boundaries, and which editor checks can support layout decisions.
The [manual content-preparation checks](BoardGeneration.md#manual-checks-for-content-preparation) cover the directed biome choices, canvas and play previews, assignment counts, and isolated recovery without repeating the prototype trial.

**Content-preparation acceptance (2026-12-10).** The owner reported PASS for the manual checklist. Unity 6000.3.21f1 also passed `RouteSketchTests` (14/14 EditMode) and `SketchPathCrossesRadioTowerAndContinuesInTheSameRun` (1/1 PlayMode with Direct3D 11), with no failures or skips. This closes the cosmetic sketch and sandbox package through `97dd032`. No separate result is logged for the optional normal-game launch. The mechanically distinct biomes in M8.2 and the campaign gates remain open.

### First pacing sketch - 2026-12-09

This is an illustrative draft, not the owner's campaign layout or a required next playtest. The existing prototype JSON has four simple paths from the fresh-run shelter to Radio Tower, each taking six days and 28 boards. The example keeps that opening and the Tower arrival unchanged.

| Day | Short branch | Long branch |
| --- | --- | --- |
| 7 | Radio Tower to short-branch checkpoint: 2 boards | Radio Tower to long-branch checkpoint: 4 boards |
| 8 | Short-branch checkpoint to junction: 3 boards | Long-branch checkpoint to the same junction: 3 boards |
| 9 | Junction to approach checkpoint: 3 boards | Same road: 3 boards |
| 10 | Approach checkpoint to draft goal: 4 boards | Same road: 4 boards |
| Whole run | 10 days, 40 boards | 10 days, 42 boards |

The split tests whether a shorter route is worth taking once the atlas carries evidence about the alternatives; the longer route must earn its extra turns in play rather than promise guaranteed supplies. Rejoining on Day 8 lets both paths use the same final approach. Neither branch may require a randomly found tool or visiting the other branch. Node labels are placeholders; this sketch does not decide biome rules, final narrative, or published IDs.

For a first comparison, assume 16 accepted turns per board, 3 seconds per accepted turn, 12 additional seconds per board for inspection and presentation, and 20 seconds per day for route decisions and transitions. This gives 640 versus 672 accepted turns and approximately 43:20 versus 45:20 for a completed run. These are planning assumptions, not measurements. Time both Tower-to-goal paths from the same starting resources in the sandbox before treating either budget as a target. Observe atlas-informed choice separately across two full runs; isolated path comparison alone does not satisfy it.

### M8.1a - Route sketch editor

**Status:** `Done` (technical acceptance, 2026-12-04; owner usability acceptance, 2026-12-07). The editor and one-road sandbox trial passed focused checks and independent review. M8.1 remains `Planned`; neither the campaign gate nor the playtest decision changes.
**Baseline:** `D:/Repos/HallowBlaze`, `M8/6/JourneyFinale`, `9b78e17176e6771b8a85ea6029ebbffdbf6024d9`, clean before work.

**Closed writes:** `Assets/Editor/BoardAuthoring/RouteSketch.cs`, `RouteSketchWindow.cs` in the same directory, `Assets/Tests/EditMode/RouteSketchTests.cs`, and the Unity-generated `.meta` companions; existing `BoardDocumentStore.cs`, `BoardAssignmentPanel.cs`, `BoardAuthoringWindow.cs`, and `BoardTestPlayLauncher.cs` in `Assets/Editor/BoardAuthoring/`; `Assets/Scripts/Core/World/WorldDefinitionJson.cs`; this roadmap. No other source, asset, settings or save changes. The launcher change is limited to distinguishing saved artifacts for other world identities during its existing single-road preflight.

**Acceptance:** In an Editor window, copy the current world, see directed roads in atlas coordinates, add and move nodes, connect them, and add, move or remove ordered segments of one road. Names are editor labels, not stable identities. Keep at least one segment per road. Set a draft goal and compare two explicit paths from a chosen origin to that goal, reporting road and board counts separately. Show the existing graph validator's diagnostics. Save and reopen a versioned external sketch using the protected authoring store, not a player save or a publication. Hand the detached world and selected segment to the existing Board Editor for assignments without changing the production loader.

**Draft boundaries:** Saving modified content creates a new file without overwriting an earlier revision. Revisions retain draft and element IDs; single-road sandbox assignments are scoped to the exact world content and are not carried to an edited graph. Display-label-only edits do not change the sandbox target.

**Usability follow-up:** Remove one selected direction without deleting its reverse. Trim affected path comparisons at the removed road. Zoom around the pointer, pan, and fit the map; render and select opposite directions separately. Empty comparisons show `Not selected`.

**Verification:** The disposable sketch beyond Radio Tower round-tripped with stable IDs, segment order, diagnostics, and path totals of two roads and two versus three boards. One road ran through the existing sandbox. The final focused sketch fixture passed all seven tests, including deletion and canvas hit testing; independent review passed. Publish only the scoped editor changes, not local sketch files.

### M8.1b - Multi-road sketch sandbox

**Status:** `Done` (technical acceptance, 2026-12-07; owner usability acceptance, 2026-12-08). This Editor-only continuation of M8.1a does not change the campaign gate or the `Planned` status of M8.1.

**Baseline:** `D:/Repos/HallowBlaze`, `M8/1b/MultiRoadSketchSandbox`, `d90335b293e5fe84beaea023ceefbc827e1cece6`. The project is clean; the owner-authorized sibling `Routes/` folder is external scratch data and is neither read nor changed by implementation.

**Closed writes:** `Assets/Editor/BoardAuthoring/RouteSketchWindow.cs`, `Assets/Editor/BoardAuthoring/BoardTestPlayLauncher.cs`, `Assets/Scripts/Presentation/Runtime/BoardAuthoringTestContext.cs`, `Assets/Scripts/GameManager.cs` (Editor-only branches), `Assets/Tests/EditMode/RouteSketchTests.cs`, `Assets/Tests/PlayMode/BoardAuthoringIsolationTests.cs`, and this roadmap. Existing scene, asset, catalogue, production loader, and save schema files are outside scope.

**Acceptance:** Launch a nonempty, contiguous, explicitly selected multi-road path to the sketch goal from its chosen origin. Preview and freeze exact edge and segment order, generation identities, and applicable saved exact assignments before Play Mode. Reject an incomplete path or unsupported board source before creating a sandbox. Reuse normal segment, arrival, and next-road checkpoint operations in one isolated run; preserve day count, resources and tools across roads. A failed next-road save must retry the same choice without committing arrival twice. Retain the prototype Radio Tower board only when its exact inbound segment supports the existing placement; arriving there must not end a test whose goal is beyond it. Finish at the sketch goal or stop the sandbox without changing the open sketch, published world, or player data. Single-road and pool test behavior is unchanged.

**Verification:** Focused Unity checks and independent review passed. Coverage includes preflight rejection before sandbox creation, exact preview order and saved assignments on repeated roads, a traversal through Radio Tower to the draft goal with checkpoint retry, manual Stop and recovery, and single-road and pool regressions. No campaign, victory, or player-save changes.

---

### Expedition PoC authoring - 2026-12-14

The next authoring target is an owner-built expedition of about 25 days, not a separate ten-day
campaign first. Use the Route Sketch and Board Editors to author the world and exact segment
assignments. `Carry Assignments From Revision` copies compatible bindings without overwriting
either revision. `Preview Expedition` and `Play Expedition` show unassigned segments and launch
the whole draft with free route choice, goal-based victory, and isolated saves. Generated boards
can stand in for unfinished segments. See the [authoring workflow](BoardGeneration.md#expedition-authoring-quick-reference).
Player comprehension, atlas-informed choice, and balance playtests wait until the PoC is
playable end to end. This does not publish a campaign or mark M8.1-M8.3 complete.

**Tutorial cards (2026-12-15):** Per-segment opt-in enables the movement-cost and eating
cards. Successful presented turns qualify only when a player step incurred a satiety cost or food
actually restored it. Closing a card records its stable ID in the existing profile, not the
run. The first prototype board enables both. Final illustrations can replace the sprite
fallbacks without changing rules or assignments.

---

## `M8.2` — Dwa biomy różniące się regułą

**Status:** `Planned` for campaign integration and human acceptance. The reusable biome definitions and the approved snow behavior are implemented.

**Priorytet:** P1  
**Powiązany kontrakt:** sekcje 15, 17 i 20.

**Rationale:** Podróż na północ potrzebuje widocznego postępu geograficznego, ale sam reskin nie zmienia decyzji. Dwa biomy wystarczą do sprawdzenia uczenia i kombinowania reguł bez produkcji pór roku.

**Obecne zachowanie:** Authored roads can reference the shared Forest or Cold zone definition. Both use the current prototype content catalog; Cold zone covers ordinary floor in snow on generated and authored boards. Legacy roads without a biome keep their previous behavior.

**Oczekiwany rezultat:** Forest keeps ordinary footsteps on non-snow ground. Walking onto snow raises the footstep propagation budget by one without changing movement cost, duration, or other noise. The graph leads north toward colder terrain. A biome defines shared appearance, available terrain/content types and accepted rules for several named routes. Each route references a biome; its segments resolve compatible content/configuration from that reference, never from the destination node or route name. Initial authoring does not introduce cross-biome route transitions.

**Zakres:** `BiomeDefinition`, shared terrain/generator/presentation catalogs, explicit route biome references, a mechanical modifier per biome and intro-to-combine pacing. Generated and authored segment boards use the same resolved catalog/rules; no copied per-route biome palettes or route-wide random map pools. The authoring chooser displays/filters these definitions after M8.2; earlier M6.9/M6.10 use an explicit prototype catalog without inventing biome content.

**Non-goals:** Bez pełnych pór roku, temperatury survival-sim, wielu skinów bez reguły i jednoczesnego wprowadzania wszystkich mechanik.

**Zależności:** `M4.6` and the accepted route/segment authoring contract. Detached content preparation does not require the owner-authored `M8.1` graph. Campaign integration still requires that graph. Exact experimental biome rules need owner approval before implementation.

**Dozwolony obszar plików:** Core/GameData Biomes/Generation, presentation art/audio, tests.

**Kryteria akceptacji:** The tester can explain the rule difference; the same modifier is visible to generator/resolver/UI; first exposure isolates the new rule; a biome is not just a sprite set. At least two distinct named routes share one biome definition while retaining their own stable segments/assignments. Authored terrain/content incompatible with the resolved biome is rejected, not silently reskinned or replaced.

**Plan testów:** EditMode modifier/generator constraints and route-to-biome/catalog resolution, batch seeds per biome, authored/generated compatibility checks, PlayMode readability and a contrast playtest. Verify that renaming a route does not alter IDs, biome resolution or saved segment content.

**Wpływ na save i kompatybilność:** Stable route definitions reference biome IDs, and segment definitions retain their exact configuration IDs/versions; active board addresses already persist the exact segment. Publication must preserve old resolved catalogs/configurations or provide an explicit versioned compatibility decision. No biome is inferred from mutable display names, and no dynamic season is stored in profile.

**Wymagany handoff:** Document the footprint contrast and observed player comprehension for both biomes.

**Snow footstep delivery (2026-12-10):** The resolver applies the same destination-based bonus to ordinary moves and moves combined with ground pickup. Explicit Snow and ordinary floor on a frozen Cold zone sketch road work with existing Listener rules. Board checks and launch preflight replay the same snow coverage; changing coverage invalidates a prior check. No other terrain, sound lifetime, action cost, save schema, or production route is changed. The closed write scope is `TurnResolver.cs`, `BoardManager.cs`, `BlueprintBoardRuntimeComposer.cs`, `BoardRuntime.cs`, `BoardSolverAdapter.cs`, `BoardAuthoringWindow.cs`, `BoardTestPlayLauncher.cs`, `NoiseTurnTests.cs`, `BoardAuthoringIsolationTests.cs`, `UnifiedBoardAuthoringTests.cs`, this roadmap, `GameDesignContract.md`, and `BoardGeneration.md`. Production biome definitions, campaign publication, and biome comprehension acceptance remain open.

---

## `M8.3` — Archetypy miejsc i prawdziwe wskazówki tras

**Status:** `Planned` for campaign-specific archetypes and observed player choices. Published prototype route hints are implemented as a separately scoped delivery below.

**Priorytet:** P1  
**Powiązany kontrakt:** sections 5, 7.3–7.5, 17, 18, and 27.3.

**Rationale:** Wybór trasy jest ciekawy, gdy informacja jest niepełna, ale wiarygodna. Stabilne archetypy pozwalają wykorzystać pamięć atlasu bez fałszywych opisów.

**Obecne zachowanie:** Node może mieć nazwę/typ, ale nie istnieje system hints powiązany ze stabilnymi cechami contentu.

**Oczekiwany rezultat:** Location and route archetypes have explicit tags/features. A `Rumored` edge may expose truthful resource-family `low`/`medium`/`high` bands and route length; `Sighted` may reveal family/icon without pretending an exact future total.

**Zakres:** Definitions/tags, per-resource-family qualitative thresholds, generator constraints proving the authored band, route-length presentation, truthful hint generation, localization, and examples per biome. Historical numeric samples belong to M8.4.

**Non-goals:** Bez proceduralnej naaarracji LLM, ukrytego procentu prawdy, perfekcyjnej informacji i dziesiątek archetypów.

**Zależności:** `M8.2` i `M2.4`.

**Dozwolony obszar plików:** Core/GameData World/Locations/Hints, Atlas UI, tests.

**Kryteria akceptacji:** Every hint is true for a stable feature or guaranteed generation band; it may be incomplete but not contradictory; `Unknown` leaks nothing; route length is not confused with supply; a tester uses at least one hint in a choice.

**Plan testów:** EditMode all hint→definition mappings, property tests across generator seeds proving no advertised band lies, PlayMode atlas states/length, and route-choice playtest.

**Wpływ na save i kompatybilność:** Profil zapisuje discovery/hint IDs tylko jeśli potrzebne; definitions używają stable IDs.

**Wymagany handoff:** Rejestr hintów z dowodem źródłowej cechy oraz obserwowane decyzje testerów.

**Prototype atlas delivery (2026-12-10):** The known directed road inspector shows length, published supply hints, actual historical observations, and discovered fixed tool sources separately. It reuses existing place kinds and road clues. For roads made entirely of supported ordinary segments, supply hints sum initial visible item-count bounds from each segment, including opening variations and fallback limits. Bands compare the whole-route count to thresholds multiplied by the number of segments: Food `Low` up to 1 per board and `Medium` up to 5; Medicine 1 and 2; Stones 2 and 4; `High` above the second threshold. Spanning two bands shows the family only. These are supply categories, not a promise of collection or of any quantity above zero. Equivalent published budgets yield equivalent hints. Unknown roads, unsupported content, sandbox plans, and incompatible active or legacy runs do not receive a published forecast. Page keys keep the selected road focused while scrolling the inspector in overlapping pages. No generator, save, or world format change. Closed scope: `WorldMapService.cs`, `OrdinaryBoardContent.cs`, `AtlasScreenController.cs`, `KeyboardMenuFocus.cs`, `WorldMapServiceTests.cs`, `BoardGenerationPipelineTests.cs`, `AtlasScreenTests.cs`, this roadmap and `GameDesignContract.md`. Campaign archetype content and observed hint-informed choices remain open.

**Authoring preview (2026-12-11):** `Preview Atlas Supply` inspects one directed sketch road without launch or a complete path. Path and saved pool launch previews also show a separate atlas supply line. Saved assignments use their exact variant's initially visible manifest; each pool contributes the bounds of one choice across all eligible saved candidates, never the seed's selected result. Supported generated segments reuse the prototype atlas's budget and band rules. Unsupported segments leave the whole road hint unknown; hidden caches do not contribute. This slice changes only `OrdinaryBoardContent.cs`, `BoardResourceAnalysis.cs`, `BoardTestPlayLauncher.cs`, `RouteSketchWindow.cs`, `RouteSketchTests.cs`, `BoardAuthoringTestPlayTests.cs`, `BoardGeneration.md`, and this roadmap. It does not publish the drafts, modify generator presets, or close the campaign and human acceptance gates.

**Captured-route atlas delivery (2026-12-12):** During route, sketch-path and pool Test Play, the atlas shows supply hints for known roads in the frozen launch, separately from historical observations. The isolated profile starts with just the first road and its endpoints sighted. The atlas and authoring preview share item-count bounds and band rules. An active pool plan must match the captured publication fingerprint and all pinned choices; the hint still represents all eligible choices, not the pinned variant. Unknown roads, uncaptured roads and unsupported segment supply do not gain forecasts. Single-board tests and ordinary gameplay are unchanged. No campaign content or production source activation is included; the campaign archetypes and observed player choices remain open.

---

## `M8.4` — Historical route-resource observations

**Status:** `Done` (2026-12-03, scoped technical acceptance)
**Priority:** P1 product pillar
**Related contract:** sections 3.1, 6.3, 7.3–7.6, 18, 22, and 27.3.

**Rationale:** A persistent atlas becomes useful metaprogression when repeated travel improves an honest memory of route supply. Storing current loot as a promise would lie; storing only prose would fail to support the player's food-versus-healing decisions.

**Current behavior:** `ProfileState` stores node/edge discovery, free-form notes/facts, and summaries, but no typed resource observation. Generated resources are board/run state, and reload/revisit has no sample identity.

**Expected outcome:** The profile stores typed observations keyed by edge and resource-family ID. One completed run/edge traversal contributes one initial-observable total; repeated complete samples produce min/max/count. Partial travel may store a separate monotonic lower bound and observed-segment count without changing the completed range.

**Scope:**

- Add immutable observation value types and idempotent merge operations.
- Add an active-leg accumulator that records each segment's initially observable supply once before collection changes it.
- Commit a complete sample only on final arrival; commit an optional partial lower bound on death/abandon according to the contract.
- Add profile DTO migration, missing-definition handling, atlas query model, and UI states for rumor versus partial versus historical range.
- Show route segment count beside aggregate supply and current health/resource context without computing a “best” route.
- Add explicit leg/observation scenarios and compare the resulting profile aggregate. Extend replay rules/version/hash only if M9.7 is already accepted.

**Non-goals:** No guarantee of ordinary loot on the next run, hidden-loot leakage, per-tile memory, cloud analytics, inventory, or automatic route recommendation.

**Dependencies:** `M8.3`, `M3.12`, `M4.6`, and accepted O-008.

**Allowed file area:** Core Profile/Travel/Knowledge/Persistence, Atlas query/presentation, resource definitions/configs, tests, and migration fixtures.

**Acceptance criteria:**

- first completed total `10` displays `Observed: 10`; a later completed total `9` displays `Observed so far: 9–10 · 2 visits`;
- reload, board revisit, collection, or leftover count cannot add or alter a sample;
- a run/edge observation key is idempotent;
- death after `k/n` segments may display `At least X · observed k/n` but never changes completed min/max/count;
- only observable/revealed supply contributes; hidden content remains unknown;
- profile observations survive death/new run and actual loot remains run/board state;
- unknown resource-family IDs degrade to a controlled placeholder without destroying other knowledge.
- repeated authored leg scenarios produce explicit expected accumulator, observation event, and profile aggregate values; after M9.7 acceptance, replay also covers these fields and rejects omitted required contributions.

**Test plan:** EditMode merge/idempotency/min-max/partial/hidden/reload/revisit scenarios; schema round-trip and v2 migration; replay/version/hash expansion only after M9.7 acceptance; PlayMode complete and partial multi-board routes; atlas readability test comparing rumor, one sample, range, and taken current-run resources.

**Save and compatibility impact:** New additive profile schema plus active-leg accumulator in run schema. Existing profiles migrate with empty observations. Published edge/resource IDs require alias/migration when renamed.

**Required handoff:** Owner matrix, exact sample event chronology, DTO mapping, screenshot of every knowledge state, and reproducible proof that a depleted revisit cannot narrow or duplicate history.

**Delivered:** The first observable board manifest is checkpointed before gameplay input. A complete sample enters the run checkpoint at final arrival, then the profile reconciliation saves it and publishes it once. Death or explicit abandonment retains partial evidence separately; returning to the menu does not end the leg. Profile v3 and Run v10 migrate older saves without observations. The atlas reports historical counts and confirmed zeros, never promised supply. M8.3 rumor authoring and M9.7 replay remain separate.

**Acceptance evidence:** Independent review passed. Scoped Unity EditMode and PlayMode covered checkpoint/Continue, profile retry, partial evidence, atlas text, and stable tool identity. Seven broader PlayMode failures reproduced on the unchanged `5c9c40b` baseline. Manual atlas screenshots and player readability sign-off were not performed.

---

## `M8.5` — Fixed tool sources and persistent atlas icons

**Status:** `Done` (2026-12-03, scoped technical acceptance)
**Owner smoke evidence (2026-11-05):** After completing the game, the owner found no atlas
marker at the axe source. Radio Tower already authors `source.radio-tower.axe`, but profile
source discovery and atlas icons are not implemented. This blocks evaluating that particular
atlas reward; moving M8.5 ahead of its gate/dependencies requires an explicit priority decision.
**Owner ordering decision (2026-11-06):** Keep M8.5 in its existing order and retain its
dependencies; do not advance it before the M7 owner retest.
**Priority:** P1
**Related contract:** sections 7.4–7.6, 13, 18, 21.3, and 27.3.

**Rationale:** A remembered tool location is a strong, concrete reward for exploration, but it is only fair if the icon corresponds to a source that reliably exists. Separating permanent discovery from current-run availability preserves both trust and run tension.

**Current behavior:** Tool definitions/instances are planned in M5, but the world has no stable source identity, profile discovery, or atlas marker. A board entity ID cannot safely identify a location across runs.

**Expected outcome:** Authored `ToolSourceDefinition` records stable source ID, tool-definition ID, physical edge-segment binding, and an optional atlas anchor for presentation. First sight permanently reveals the correct atlas icon. Each new run restores one instance at every fixed source; pickup marks it `taken` only for the current run.

**Scope:** Source definitions and validation, deterministic `BoardAddress` binding, optional node/segment atlas anchor, sight event, profile discovered-source IDs, current-run taken state, atlas query/presentation, M5 tool-pickup integration, explicit sight/take/reload scenarios, and content examples with multiple axe/shovel sources. Replay/version/hash expansion is conditional on M9.7 acceptance.

**Non-goals:** No guarantee for ordinary random consumables, tool respawn within the same run, permanent carried tools, shop, crafting, repair, or mandatory exit requiring a tool.

**Dependencies:** `M5.6`, `M8.3`, `M3.11`, and accepted O-008.

**Allowed file area:** Core/GameData World/Tools/Profile/Travel/Persistence, Generation fixed-feature binding, Atlas presentation, tests, and migration fixtures.

**Acceptance criteria:**

- source ID, tool definition ID, tool run-instance ID, and board entity ID remain distinct;
- a node-anchored icon still resolves its physical source through one stable edge segment, identifies the owning inbound route unambiguously, and never implies a node-local board or availability from another edge;
- sight without pickup persists the exact icon across death/new run;
- taking a source shows `taken` for the current run, does not erase profile knowledge, and cannot duplicate on reload/re-entry;
- the same source returns once in the next run and every authored fixed source is present for supported seeds/fallbacks;
- multiple sources of the same tool remain independently discoverable;
- validator proves every mandatory exit has a tool-free path.
- sight/take/reload scenarios reproduce explicit discovered/taken state; after M9.7 acceptance, replay also covers both authoritative fields and rejects missing contributions.

**Test plan:** Definition/ID validation, profile migration/idempotency, explicit sight/take/reload sequences, replay/version/hash expansion only after M9.7 acceptance, generator and fallback presence across representative seeds, PlayMode sight/pickup/reload/death/new run, atlas icon/taken-state readability, and softlock validation.

**Save and compatibility impact:** New additive profile list of discovered source IDs and run state for taken source IDs; missing definitions use controlled placeholders/diagnostics. World-definition version changes when published source bindings change.

**Required handoff:** Source registry with exact stable bindings, owner/ID table, atlas screenshots before sight/after sight/after pickup/new run, and generator proof for each fixed source.

**Delivered:** The existing `source.radio-tower.axe` (`axe.basic`) is bound to `road.ridge-radio-tower` / `segment.ridge-radio-tower.arrival` in every published Radio Tower variant. The atlas shows the marker only after a saved sighting and distinguishes available from taken on that inbound road. Profile v4 retains sightings across runs. Run v11 retains taken IDs and the exact displaced tool from a source exchange. The transfer checkpoint preserves equipment and depletion without persisting unrelated local turns; failed writes can retry without replaying the turn. Earlier saves migrate with no inferred sights or taken sources. No published board or world layout changed; additional axe and shovel sources are exercised in fixtures, not added to the production route.

**Acceptance evidence:** Independent review passed. Scoped Unity validation covered all retained Radio Tower variants, the mandatory tool-free exit, simultaneous independent sources, the atlas marker, save retry during playback, Continue, death and a new run. Two legacy route-cost and two tool-exchange raster failures reproduced on the unchanged `fd2129c` baseline. Manual atlas screenshots and player readability sign-off were not performed.

---

## `M8.6` — Finał i jawne zwycięstwo

**Status:** `Planned`  
**Priorytet:** P1  
**Powiązany kontrakt:** sekcje 19, 20 i O-001.

**Rationale:** Skończony cel nadaje podróży sens i umożliwia ocenę pacingu. Sam rosnący licznik dni nie mówi, czy gracz opanował systemy ani kiedy run jest kompletny.

**Obecne zachowanie:** Istnieje game over, lecz brak docelowego `Won` i finałowego node z zakończeniem.

**Oczekiwany rezultat:** The finale is the authored final route segment around day ten. It tests known rules without an unannounced mechanic, emits `Won` from its exact `BoardAddress`, closes the run, and preserves the profile.

**Zakres:** Final edge-segment definition/template and `BoardAddress`, destination/final-node narrative context, win condition, lifecycle, and minimal presentation/narrative consistent with resolved O-001.

**Non-goals:** Bez cutsceny wysokobudżetowej, new game+, boss fight jako tradycyjna walka i obowiązku kompletnego atlasu.

**Zależności:** `M8.1`–`M8.5`, bramki M3-M7 oraz rozstrzygnięcie O-001 przed finalnym tekstem.

**Dozwolony obszar plików:** Core outcome/session, final GameData/scene/presentation, tests.

**Kryteria akceptacji:** Finał jest osiągalny co najmniej jedną trasą bez kompletowania mapy; win i death są rozłączne zgodnie z O-002; po win `Continue` nie wznawia zakończonego runu; atlas pozostaje.

**Plan testów:** Automated route/final validation, PlayMode win lifecycle/restart, ręczne przejście minimalnej i alternatywnej trasy.

**Wpływ na save i kompatybilność:** Run zapisuje terminal `Won`, następnie jest archiwizowany/usuwany zgodnie z lifecycle; profil zachowuje discovery.

**Wymagany handoff:** Warunek zwycięstwa, minimalna ścieżka, zachowanie save przed/w trakcie/po finale.

---

## `M8.7` — Podsumowanie wyprawy i dziennik trasy

**Status:** `Planned`  
**Priorytet:** P1  
**Powiązany kontrakt:** sekcje 4, 5.4, 19 i O-005.

**Rationale:** Po śmierci lub zwycięstwie gracz powinien rozumieć przyczynę, przebytą trasę i trwałe odkrycia. To wzmacnia chęć kolejnego runu lepiej niż leaderboard surowej liczby dni.

**Obecne zachowanie:** Game over koncentruje się na wyniku/liczbie dni i zewnętrznych rekordach.

**Oczekiwany rezultat:** The local screen shows structured completed and interrupted route legs, terminal cause, used tools, key decisions, new node/edge/facts, new resource observations, and newly sighted fixed sources; it can continue to atlas or a new run.

**Zakres:** Run summary model from structured travel/events, UI, Field Notes/Atlas integration, and a bounded private local history if schema cost remains reasonable. Reserve event categories for future item collected/used/discarded without adding inventory now.

**Non-goals:** Bez publicznego leaderboardu, oceniania „optymalności”, trwałych bonusów mocy i śledzenia danych bez zgody.

**Zależności:** `M8.6`, `M8.4`, `M8.5`, and `M5.7`; O-005 resolves that private summary precedes any online feature.

**Dozwolony obszar plików:** Core Summary/Profile, Presentation Summary/Atlas/Notes, persistence, tests.

**Kryteria akceptacji:** Przyczyna końca odpowiada events; nowe odkrycia są odróżnione od starych; summary nie zmienia stanu; restart zachowuje profil; można rozpocząć kolejny run bez zewnętrznej sieci.

**Plan testów:** EditMode aggregation różnych outcomes, PlayMode death/win/restart, ręczny test czytelności.

**Wpływ na save i kompatybilność:** Opcjonalna historia ma limit i schema migration; brak danych osobowych lub sieciowego uploadu.

**Wymagany handoff:** Screenshoty death/win oraz mapping każdego pola summary do źródłowego event/state.

---

## `M8.8` — Stabilizacja, dostępność i playtest vertical slice

**Status:** `Planned`  
**Priorytet:** P0 release gate  
**Powiązany kontrakt:** sekcje 18–22.

**Rationale:** Vertical slice ma odpowiedzieć, czy pełna pętla jest zrozumiała i regrywalna, nie tylko czy każda mechanika działa osobno. Stabilizacja musi poprzedzić rozszerzanie kampanii.

**Obecne zachowanie:** Wszystkie systemy istnieją, ale nie przeszły wspólnej macierzy jakości, dostępności, performance i obserwacji wielu runów.

**Oczekiwany rezultat:** Kandydat vertical slice przechodzi automatyczne bramki, pełny smoke, checklistę dostępności i 8–12 obserwowanych sesji; powstaje decyzja dalszego zakresu.

**Zakres:** Regression pass, seed gate, save corruption/restart, input/UI scaling, sygnały nie tylko kolorem, możliwość wyłączenia/przyspieszenia animacji, lokalna opt-in telemetryka testowa lub ręczne arkusze oraz triage.

**Non-goals:** Bez nowych głównych mechanik, monetyzacji, kampanii 40-dniowej, publicznego uploadu telemetryki i poprawiania wszystkich sugestii testerów bez priorytetu.

**Zależności:** `M8.1`–`M8.7` oraz wszystkie wcześniejsze bramki.

**Dozwolony obszar plików:** Najpierw tests/docs/config; każda poprawka produkcyjna powstaje jako osobny child ticket z własnym zakresem i review.

**Kryteria akceptacji:** Zero P0/P1 defects; 10 000 seeds green; save recovery green; most testers understand atlas persistence, rumor versus observation, route length, and intents; some voluntarily begin another run and use prior supply/tool knowledge; finale reachable; no secret or required network.

**Plan testów:** Pełne EditMode/PlayMode, dwa powtórne batch runs, manual smoke macierzy rozdzielczości/inputu, 8–12 playtestów z wcześniej zdefiniowanymi pytaniami.

**Wpływ na save i kompatybilność:** Test aktualizacji z ostatniego wspieranego schema; backup i recovery obowiązkowe.

**Wymagany handoff:** Release report with results, defects, and qualitative metrics; one core verdict (`expand`, `iterate core loop`, or `stop/pivot`) plus a separate inventory verdict (`proceed to M10`, `defer M10`, or `reject/revise M10`).

### Bramka M8

Vertical slice is complete only after `Accept` of `M8.8`. Implementing the feature list is insufficient: observed players must understand atlas knowledge, route observations, predictable turns, and why they would begin another run. M10 remains deferred until its separate verdict is `proceed to M10` or the owner explicitly overrides that gate.

---

# M9 — Po vertical slice: zadania świadomie odroczone

---

## `M9.1` — Snapshot i wznowienie środka planszy

**Status:** `Deferred`

**Powiązany kontrakt:** sekcje 6.2, 10, 16 i 20.

**Rationale:** Exact-turn resume requires stable BoardState/resolution and coverage of every shipped dynamic system; an early snapshot would double migration work. Portable replay is not a prerequisite. Without mid-board persistence, Exit to Menu or closing the game followed by Continue resets uncommitted actions to the same board's initial state.

**Obecne zachowanie:** M1.10 odtwarza deterministycznie ten sam początkowy układ planszy i ostatnią zatwierdzoną granicę runu. Nie zachowuje mutacji środka planszy: pozycji aktorów, zebranych przedmiotów, uszkodzonych lub zniszczonych przeszkód, stanu przeciwników, zasobów po turach, hałasu ani efektów pola. `Exit to Menu → Continue` działa więc jak reset bieżącej planszy.

**Oczekiwany rezultat:** `Continue` po wyjściu do menu, kontrolowanym zamknięciu aplikacji lub awarii odtwarza ostatni atomowo zapisany, zakończony stan tury. Ponowne wczytywanie nie przywraca zużytych zasobów, zebranych łupów, pokonanych przeciwników ani zniszczonych przeszkód i nie pozwala rerollować wyniku RNG.

**Zakres:** Versioned DTO for full `BoardState`, entity identities/state, actors, run resources, completed turn number/phase, active route address and observation accumulator, tools, obstacles, ground items, effects, noise, and deterministic RNG streams. If activated after M10, it also includes satiety, carried item instances, bag placements, and both pockets. Atomic checkpoint at a completed-turn boundary, mandatory flush before `Exit to Menu`/controlled shutdown, migration, backup, recovery, and exact-turn resume.

**Non-goals:** Cloud sync, zapis w trakcie animacji lub nierozstrzygniętej komendy, serializacja `GameObject`, `Transform`, colliderów, prefabów albo Unity `InstanceID`.

**Zależności:** `M3.2`, `M3.5`, `M3.10`, `M3.11`–`M3.12`, all dynamic systems included in the snapshot, and `M8.8`. If M10 ships before this card is activated, M10.1–M10.6 are additional dependencies; otherwise M9.1 must be reopened when M10 adds inventory state.

**Dozwolony obszar plików:** Core Persistence/Board/Turns i testy.

**Kryteria akceptacji:** After representative turns, Exit to Menu -> Continue and process restart preserve every inventoried board/run/completed-turn field and the next command's explicit expected result. Repeated Continue restores neither loot, health, satiety/legacy food, tool charges, enemies, obstacles, nor route observations and does not change gameplay RNG. If M10 is present, it cannot restore consumed/discarded items or an earlier bag/pocket layout. A snapshot never represents half a command or modal draft; corruption returns to one coherent backup. Missing/older snapshots have an explicit migration or accepted fallback to the safe M1.10 boundary. Diagnostic hash parity is additional coverage only after M9.7 acceptance.

**Plan testów:** Per-field/entity round-trip; explicit state and next-command assertions before exit and after Continue; pickup, obstacle destruction, tool use, damage, enemy movement/death, repeated Continue, process restart, crash injection before/during/after atomic replacement, and previous-schema migration. Add replay/hash parity only if M9.7 is already accepted.

**Wpływ na save:** Nowa wersja schema z migracją. Dotychczasowy zapis granicy M1.10 pozostaje jednoznacznym fallbackiem dla save'ów bez snapshotu, jeśli migracja nie może odtworzyć stanu środka planszy.

**Wymagany handoff:** Tabela wszystkich pól snapshotu i ich właścicieli, punkty checkpointu/flush, macierz exploitów resetu oraz wyniki round-trip, restart i crash injection.

---

## `M9.2` — Rozbudowa kampanii do 20–25 dni

**Status:** `Deferred`  
**Powiązany kontrakt:** sekcje 7.1, 17, 19 i 20.  
**Rationale:** Więcej contentu ma sens dopiero, gdy 10-dniowa pętla generuje dobrowolne powtórki; długość nie naprawi słabej decyzji.  
**Obecne zachowanie:** Vertical slice kończy się około dnia 10.  
**Oczekiwany rezultat:** Dłuższy pacing bez rozmycia wiedzy atlasu.  
**Zakres:** Graph, variable route-segment lists, content/supply budgets, and combinations of learned rules; pacing includes total boards, turns, and estimated session time rather than day count alone.
**Non-goals:** Automatyczne 30–40 dni i losowy makrograf.  
**Zależności:** Pozytywna decyzja `expand` z `M8.8`.
**Dozwolony obszar plików:** Zostanie określony przed `Ready`.  
**Kryteria akceptacji:** Każdy nowy odcinek wnosi kombinację decyzji, graf pozostaje osiągalny, a pacing nie wymaga kompletowania atlasu.  
**Plan testów:** Walidacja całego grafu, seed gate per biome oraz playtest długości/retencji sesji.  
**Wpływ na save:** Stable IDs i migracje.  
**Wymagany handoff:** Pacing/content budget i dowód potrzeby rozszerzenia.

---

## `M9.3` — Pory roku

**Status:** `Deferred`  
**Powiązany kontrakt:** sekcja 15.  
**Rationale:** Pory roku dodają drugą oś czasu i dużą macierz contentu, która może mylić geograficzne ochładzanie podróży na północ.  
**Obecne zachowanie:** Biomy i ewentualna pogoda opisują przestrzeń/bieżący run.  
**Oczekiwany rezultat:** Tylko po osobnym prototypie mechanicznie znaczący cykl sezonowy.  
**Zakres:** Do ustalenia po playtestcie.
**Non-goals:** Sezon jako reskin.  
**Zależności:** `M9.2` i osobna decyzja kontraktu.
**Dozwolony obszar plików:** Niedookreślony — karta nie może przejść na `Ready`.  
**Kryteria akceptacji:** Sezon tworzy odrębne decyzje i nie zaciera kierunku podróży.  
**Plan testów:** Osobny prototyp A/B oraz playtest rozumienia osi geografia–czas przed produkcją contentu.  
**Wpływ na save:** Prawdopodobna nowa oś profile/world state.  
**Wymagany handoff:** Prototyp i wynik playtestu przed produkcją contentu.

---

## `M9.4` — Daily/Endless Mode

**Status:** `Deferred`  
**Powiązany kontrakt:** sekcja 19.  
**Rationale:** Tryby regrywalności powinny wzmacniać działającą kampanię, a nie zastępować brak finału.  
**Obecne zachowanie:** Jedna skończona kampania vertical slice.  
**Oczekiwany rezultat:** Osobne, jasno oznaczone tryby po stabilizacji core.  
**Zakres:** Seed rules, scoring i oddzielny lifecycle do zaprojektowania.  
**Non-goals:** Włączenie ich do MVP.  
**Zależności:** `M8.8` i osobna decyzja produktu.
**Dozwolony obszar plików:** Niedookreślony.  
**Kryteria akceptacji:** Reprodukowalny daily, brak uszkodzenia profilu kampanii i jasny cel endless.  
**Plan testów:** Cross-machine seed vectors, lifecycle isolation, offline mode i playtest motywacji.  
**Wpływ na save:** Oddzielne run types/schema fields.  
**Wymagany handoff:** Projekt trybu i dowód, że rozwiązuje obserwowaną potrzebę.

---

## `M9.5` — Tradycyjna walka, crafting i trwała moc

**Status:** `Deferred`  
**Powiązany kontrakt:** sekcje 1, 3, 13.1, 19 i 20.  
**Rationale:** Te systemy przesunęłyby grę z logicznego unikania/manipulacji w stronę statystyk i grindu, maskując problemy czytelności.  
**Obecne zachowanie:** Konflikt opiera się na pozycji, zasobach, intentach i narzędziach użytkowych.  
**Oczekiwany rezultat:** Brak implementacji bez jawnej zmiany kontraktu i prototypu dowodzącego wartości.  
**Zakres:** Tylko przyszły design spike.  
**Non-goals:** Damage numbers, loot rarity, skill tree w bieżącej roadmapie. The accepted M10 spatial bag, consumables, and satiety pressure are explicitly not part of this deferred combat/crafting/permanent-power proposal.
**Zależności:** Osobna zmiana `GameDesignContract.md`.  
**Dozwolony obszar plików:** Brak do czasu nowej karty.  
**Kryteria akceptacji:** Muszą zostać napisane po jawnej zmianie decyzji; ticket nie może wcześniej przejść na `Ready`.  
**Plan testów:** Najpierw izolowany prototype/playtest porównujący decyzje logiczne z wariantem walki; produkcyjne testy dopiero po ADR.  
**Wpływ na save:** Prawdopodobnie wysoki; wymaga planu migracji.  
**Wymagany handoff:** ADR z alternatywami i wpływem na core promise.

---

## `M9.6` — Publiczny leaderboard

**Status:** `Deferred` — wymaga przyszłej, osobnej decyzji produktowej i modelu bezpieczeństwa
**Powiązany kontrakt:** sekcje 19, 21.5, O-005 i Appendix A.  
**Rationale:** Wynik liczby dni traci sens przy skończonym finale, a bezpośredni zapis z klienta nie może bezpiecznie przechowywać prywatnego credentialu.  
**Obecne zachowanie:** Stara integracja Dreamlo została usunięta z bieżącego klienta w `M0.10`; `M0.9` dokumentuje odłożenie funkcji i zaakceptowane ryzyko historycznej wartości.
**Oczekiwany rezultat:** Jeśli dane uzasadnią funkcję, nowa metryka i kontrolowany backend bez sekretu w kliencie.  
**Zakres:** Osobny projekt po MVP.  
**Non-goals:** Ponowne osadzenie prywatnego klucza.  
**Zależności:** `M8.8`, ponowne otwarcie O-005 oraz nowa decyzja infrastrukturalna i bezpieczeństwa.
**Dozwolony obszar plików:** Niedookreślony.  
**Kryteria akceptacji:** Zaakceptowany threat model, brak sekretu w kliencie, offline fallback i jawna polityka danych.  
**Plan testów:** Security review, abuse/rate-limit tests, awaria sieci i brak zależności profilu od usługi.  
**Wpływ na save:** Lokalny profil nie może zależeć od dostępności usługi.  
**Wymagany handoff:** Security review przed pierwszym requestem produkcyjnym.

---

## `M9.7` - Portable bug replay for real testers and players

**Status:** `Deferred` - owner decision 2026-10-13; not an M3, generator, save, atlas, or inventory gate.
**Priority:** P2 until a concrete user need is demonstrated
**Related contract:** sections 16, 21.2, 22, and 27.9.

**Rationale:** Exported replay pays for its maintenance when a tester/player can send a difficult-to-reproduce sequence and a developer can run it locally. Until that workflow is needed, authored scenarios already verify rules without maintaining a second portable description of every gameplay field.

**Activation trigger:** Actual testers/players report bugs that authored fixtures or seed-plus-steps cannot reasonably reproduce, a named recipient and local artifact handoff workflow exist, and the owner approves the cost. Real users alone do not automatically activate the card. Otherwise keep it Deferred.

**Expected outcome:** A tester can opt into bounded diagnostic recording and manually export an artifact; a developer can validate it and reproduce its commands through the existing controller, with an earliest-mismatch report. No second AI or resolver is implemented.

**Scope:** The four future tasks below. Before Ready, inventory every authoritative mechanic already shipped, choose supported build/rules/format versions and a stable initial boundary, split implementation into bounded source/test assignments, and define exact filters and write scopes. This planning does not authorize code or configuration changes now.

**Coverage boundary:** Start from an exact fresh active board after initial planning, before its first command. Include full board/entity/definition values, run resources/tools/travel address/history, player identity, enemy cadence and retained plans, controller terminal state, and any authoritative noise/effect/inventory/RNG inputs already implemented. Preserve semantic command/route/slot order; sort only unordered collections. Rebuild independent owners through public APIs without replanning initial intents. Do not invent future RNG or use player-save DTOs as the diagnostic state contract. Player profile storage, Unity objects, clock, animation, and cosmetic randomness are not gameplay hash inputs.

**Extension rule after acceptance:** Each later authoritative field, rule parameter, or command type updates the independently required field/owner inventory, supported rules version, capture/restore, tagged codec, canonical hash coverage, and mutation/omission tests together in its owning ticket. The required inventory cannot shrink merely because a supplied contributor disappears. Unsupported versions/tags fail before replay effects; there is no automatic public cross-version compatibility promise.

**Build/performance boundary:** Tests and offline replay run separately from gameplay. Recording is Editor/Development-only and opt-in, with bounded memory/history and explicit export. A disabled recorder bypasses capture, encoding, hashing, and writes before doing that work. Normal release gameplay has no diagnostic recorder work; the same controller/rules and normal command validation remain in all builds. Measure enabled/disabled costs rather than assuming hashing is free.

**Non-goals:** No network/anti-cheat, automatic telemetry/upload, animation video, player-save migration, mid-board resume, arbitrary CLR-type materialization, duplicated rules, or unconditional release recording.

**Dependencies:** The activation trigger and all accepted mechanics included in the initial coverage inventory. Use actual accepted BoardAddress/generator APIs when available; neither M10 nor optional M9.1 is mandatory unless its state is already shipped.

**Allowed file area:** None until Ready. Define a closed source/test/build scope per child; keep artifacts and validation reports outside the Unity project. No package, assembly, scene, prefab, or settings changes are implicitly authorized.

**Acceptance criteria:** An actual tester-originated or representative synthetic recording is exported, strictly decoded, and reproduced locally with nonzero passing evidence. A controlled command/state change identifies the first divergent boundary. Omitted authoritative owners fail rather than producing partial hashes. Release/disabled paths perform no diagnostic capture/hash/write; bounded-history and profiler evidence satisfy owner-approved budgets. Sensitive profile files/secrets are not exported.

**Save and compatibility impact:** A separate diagnostic format/rules version, not player-save compatibility or a resume feature. Build/rules mismatches are explicit; historical recordings are never silently reinterpreted.

---

## `M9.7.1` - Define complete portable inputs and canonical comparison

**Status:** `Deferred`
**Rationale:** A transferred bug report is useful only if it carries every input that affects the recorded decisions, not merely a seed and actor positions.
**Scope:** Inventory shipped owners/fields; define versioned explicit command tags, immutable initial descriptions, public independent restoration, deterministic framed encoding, independently required contributions, canonical state hash, and a strict structured JSON codec. Include full current route/resource/tool/enemy/inventory inputs where shipped; do not freeze the old node-only M3 assumptions.
**Acceptance criteria:** Synthetic round-trips preserve all fields and semantic order; culture and unordered insertion do not change canonical values. Per-field mutations and omitted owners are detected. Duplicate/unknown fields, invalid associations, commands/tags, and unsupported versions fail before execution; type-name-driven object creation is disabled.
**Test plan:** Focused codec/capture/encoding/coverage EditMode vectors and malformed-input tests, defined before Ready.
**Dependencies:** M9.7 activation and accepted public read/restore APIs. Missing access requires a separately scoped prerequisite.

---

## `M9.7.2` - Reproduce artifacts through the existing controller

**Status:** `Deferred`
**Rationale:** Reproduction must run the real gameplay rules; a second decision implementation could agree with itself while missing the reported bug.
**Scope:** Rebuild fresh owners, restore initial locked plans without replanning, decode the ordered attempts, and call the existing controller once per attempt. Compare initial/post-attempt state hashes and accepted/rejected results; report the first mismatch with build/rules/seed/address, attempt index, accepted-turn count, command, and expected/actual values.
**Acceptance criteria:** Equal traces pass; injected initial/command/result/state changes report the earliest boundary. Rejected and post-terminal attempts cost nothing. No mutable owners are shared with the recording run, and malformed artifacts cannot partially execute.
**Test plan:** Authored turn traces plus intentional divergence, missing/extra-frame, rejection, and terminal EditMode cases.
**Dependencies:** `M9.7.1`.

---

## `M9.7.3` - Add opt-in bounded Development recording and export

**Status:** `Deferred`
**Rationale:** A replay format without a way for real testers to collect the failing sequence does not solve bug-report reproduction.
**Scope:** Add an explicitly enabled Editor/Development recording boundary around completed command attempts. Observe the sole controller result without resolving/planning again; distinguish attempts from accepted turns. Retain a complete initial state and bounded trace. When the limit is reached, stop/mark recording incomplete or use another explicitly approved reconstructible boundary; never silently discard the required command prefix. Manually export to an explicit external location. Exclude release recording and short-circuit the disabled path before capture/hash work.
**Acceptance criteria:** One admitted command has one resolution and one recorded frame; rejected results preserve state. Lifecycle replacement/cancellation cannot mix boards. Length/size limits have explicit behavior; unsupported/incomplete traces are diagnosed. Release and disabled paths create no diagnostic snapshots, hashes, history, or file writes.
**Test plan:** Command-count/state-isolation, enabled/disabled/release compilation, bounded-history, cancellation/replacement, and export checks; no tests touch real player storage.
**Dependencies:** `M9.7.2` and a named tester handoff workflow.

---

## `M9.7.4` - Validate tester reproduction and measured overhead

**Status:** `Deferred`
**Rationale:** The feature is justified by a working bug-report workflow and acceptable measured costs, not merely passing serialization tests.
**Scope:** Collect a real or representative tester trace, export/decode/reproduce it in a fresh process, and introduce a controlled first divergence. Profile representative turns with recording on/off, retained memory/allocations, and explicit export latency. Verify release recording exclusion and parity of the shared rules in all builds. Agree budgets before measurements; record an owner Accept/Revise/Defer verdict.
**Acceptance criteria:** A recipient can reproduce the reported sequence from the artifact without private profile files. The earliest mismatch is actionable; all shipped owner/field coverage is audited. Limits and measured CPU/allocation/memory/export costs meet the agreed budgets, and disabled/release paths perform no recorder work. No external upload is required.
**Test plan:** End-to-end local artifact workflow, fresh automated reports, profiler captures, and representative Development/release build checks.
**Dependencies:** `M9.7.1`-`M9.7.3`.

---

## `M9.8` - Scent-tracking zombie and wind feasibility idea

**Status:** `Deferred` - idea recorded 2026-11-02; lowest-priority optional idea, not an implementation commitment.
**Priority:** P3; revisit after the stone-lure verdict and other accepted work, including M10 if activated. Its position in M9 does not give it execution priority over M10.
**Related contract:** Sections 11, 12, 15 and 22 are constraints, not an accepted scent or wind specification.

**Rationale:** Scent and wind could create a different spatial puzzle, but add propagation, persistence and readability costs. First establish whether sound-based manipulation already supplies enough depth.

**Current behavior:** Listener hears explicit noise; Shambler pursues under its accepted rule. Neither has scent perception, and there is no accepted wind-dependent scent model.

**Expected outcome:** Only after explicit future activation, a bounded design/feasibility proposal and an owner Go/Revise/Defer verdict establish whether an isolated prototype is justified.

**Scope:** Explore one scent-following archetype with visible, deterministic rules. Consider fixed wind direction per board as the first experiment, not a changing weather simulation. Before implementation, decide emission/trail ownership, propagation around obstacles, duration/decay, wind strength/direction, target selection, tie-breaks, interaction with sound, locked-intent timing, reset/save behavior and how the player can inspect or infer the actionable footprint. Split approved implementation into separately scoped cards only after the design verdict.

**Non-goals:** Implementation now, continuous fluid simulation, hidden tracking or random perception, automatic Shambler/Listener rule changes, dynamic wind/weather, a new campaign gate, or dependencies for stones, M8 or M10.

**Dependencies:** An owner-approved revisit after `M5.11` and `M8.8`, plus a separate scent/wind product-contract decision. Completing those cards does not automatically activate this idea. If M10 is activated, defer this revisit until its accepted gate unless the owner explicitly reprioritizes.

**Allowed file area:** None while Deferred. A future documentation spike must define its own closed scope before Ready; this card grants no code, asset or settings writes.

**Acceptance criteria:** For a future spike, compare a scent proposal against the sound-only baseline, resolve the listed rule choices, show examples that explain detection and next actions without hidden information, and obtain an owner verdict. Any positive verdict plans a prototype rather than claiming a tested mechanic or approving rollout.

**Test plan:** No tests now. A future proposal must define deterministic propagation/obstacle/decay/wind/tie-break and accepted/rejected-command scenarios, plus a small human-readability comparison before content production. Fixed-wind and no-wind examples must demonstrate a meaningful decision difference.

**Save and compatibility impact:** Undecided and explicitly blocking implementation. Scent trails and current wind would have declared owners and reset boundaries; any persisted additions require schema/migration and isolated round-trip/recovery tests. No format change is authorized now.

**Required evidence:** Future feasibility proposal, alternatives/costs, readable scenario examples and explicit owner Go/Revise/Defer decision. Until then, keep this card Deferred at the bottom of the optional-ideas backlog.

---

# M10 — Spatial Inventory and Resource Pressure

M10 is intentionally listed last. Its normal activation requires an explicit `proceed to M10` verdict from `M8.8` or a later explicit owner override; optional M9 work is not required. On 2026-11-25 the owner explicitly activated `M10.1` ahead of the no-backpack playtest, authorized its Unity validation, and then requested the next task, `M10.2`. On 2026-11-26 the owner requested continuation to `M10.3` and subsequently `M10.4`. Validation is scoped to runtime rather than authoring-window tests, using headless Unity. These overrides do not close the outstanding human playtest/release gates or activate M10.5 and later cards.

---

## `M10.1` — Item catalogue and spatial `InventoryState`

**Status:** `Done` — 2026-11-25; Unity import, compilation, and focused EditMode validation passed.
**Priority:** P1 by explicit owner override on 2026-11-25
**Related contract:** sections 3.2, 6, 13, 21.3, and 27.1/27.4.

**Rationale:** Item footprint and ownership are domain rules, not UI coordinates. A pure model must prove that items cannot overlap, escape the bag, occupy two containers, or become confused with tool equipment before pickup and presentation depend on it.

**Current behavior:** The detached consumable catalogue and spatial inventory model are implemented. Production food remains a special `AutomaticFoodReward` on a board entity, and tool slots remain the only equipment attached to `RunState`; carrying and resource integration belong to subsequent M10 cards.

**Expected outcome:** Immutable `ItemDefinition` data uses stable textual IDs, rectangular width/height, resource family/category, quick-pocket eligibility, and effect ID. Run-local `ItemInstanceState` has a distinct stable instance ID. A pure `InventoryState` models a `3×3` main grid and two one-item pockets while leaving two tool slots separate.

**Scope:** Definition/instance/placement value types, catalogue validation, bag/pocket queries, atomic pure placement/repack validation, new-run factory for an empty built-in backpack, and representative test definitions including `1×1` berries and a `1×2` drink.

**Non-goals:** No `RunState` integration or save migration yet; no use effects, pickup, UI, turn command, rotation, irregular shapes, stacks, weight, expansion, crafting, spoilage, rarity, or drop-to-ground.

**Dependencies:** Positive M10 verdict, `M4.4`, `M5.2`, `M5.6`, and accepted O-009.

**Allowed file area:** Core Items/Inventory definitions and tests; GameData item definitions only if required for validation. No scenes or prefabs.

**Acceptance criteria:**

- main grid is exactly `3×3` in the initial configuration;
- fixed-orientation rectangular items reject overlap and out-of-bounds placement;
- each item instance exists in at most one main-grid placement or one pocket;
- each pocket accepts exactly one `QuickPocketEligible` item with width `1` and height `1..3`; even `1×1` occupies the pocket;
- two inventories/runs never share mutable item instances;
- tool slots are neither bag cells nor pockets;
- duplicate/unknown definition and instance IDs fail with typed diagnostics.

**Test plan:** Exhaustive placement tests for all anchors/footprints on `3×3`, overlap/duplicate/pocket compatibility, immutability/copy isolation, catalogue validation, and property-based random layout validation.

**Save and compatibility impact:** None in this card because the model is not yet attached to authoritative `RunState`. DTO shape and migration are owned by M10.3.

**Required handoff:** Item definition/instance/container ownership diagram, placement invariants, rejected-case catalogue, and proof that tool equipment remains separate.

**Implemented boundary (2026-11-25):** The pure model lives in the existing engine-free `HallowBlaze.Core.State` assembly. `ItemCatalog` copies and validates immutable definitions; `ItemInstanceState` carries immutable instance/definition IDs. `InventoryState.CreateEmpty` constructs an independent empty `3x3` bag plus left/right pockets without attaching it to `RunState`. Existing food, tool equipment, run factories, DTOs, scenes, prefabs, and economy are unchanged. Representative berries (`1x1`) and drink (`1x2`) definitions are test content only, not new production supply.

```mermaid
flowchart LR
   Catalog[ItemCatalog] --> Definition[Immutable ItemDefinition]
   Inventory[Immutable InventoryState] --> Placement[InventoryPlacement]
   Placement --> Instance[Immutable ItemInstanceState]
   Instance -->|definition ID| Definition
   Placement --> Container[Main grid or left/right pocket]
   Run[Existing RunState] --> Tools[Two separate tool slots]
```

**Placement invariants:** `TryCreate` publishes a complete copied layout or no inventory. `TryPlace` adds one distinct instance without moving existing items. `TryRepack` validates the complete destination at once, allowing swaps without intermediate collisions, but requires exactly the existing instance-to-definition set: it cannot add, consume, rename, or replace items. Both instance operations return the original unchanged snapshot on rejection. Read-only collections and immutable items prevent shared mutable ownership between inventories. Anchors are zero-based horizontal/vertical cell coordinates; no rotation is inferred. Pocket anchors must be `0.0`; even a `1x1` item occupies the whole pocket.

**Typed rejected cases:** `InventoryValidationException.Diagnostic` identifies invalid textual IDs, nonpositive footprints, null catalogue entries, and duplicate definition IDs. Layout operations return `InventoryDiagnostic` for unknown definitions, duplicate instance IDs across any containers, null layout/placement, invalid container, out-of-bounds anchors/rectangles, overlap, incompatible pocket, occupied pocket, and repack item-set mismatch. Definition and instance lookup is ordinal; unknown content is never silently substituted. Positive oversized definitions may exist as content but cannot fit an incompatible container.

**Managed-only validation:** The complete production slice compiles as C# 9 / `netstandard2.1` with XML documentation and warnings treated as errors. The existing project NUnit framework, run by an external temporary .NET 10 harness against the exact source files, passed all **30/30 tests**, zero failed/skipped/inconclusive. Coverage includes 400 footprint/anchor trials, all 1296 in-bounds rectangle pairs, both pockets over eligibility/footprint combinations, cross-container duplicate IDs, immutable collection/copy isolation, integer extremes, whole-layout swaps and rejected item loss/substitution, and 4500 deterministic random layouts across seeds `101`, `1729`, and `20261125` checked against an independent ownership/cell oracle.

**Unity completion (2026-11-25):** After the owner authorized Unity, CLI discovery found no reachable Pipeline server and no running Editor for this project. A single Unity `6000.3.21f1` batchmode invocation imported the seven C# assets, generated their `.meta` files, compiled the project, and ran `unity test <project> --mode EditMode --filter HallowBlaze.Tests.EditMode.InventoryStateTests --output <external-report> -- -nographics -logFile <external-log>`. The fresh Unity Test Framework XML reports **30/30 passed**, zero failed/skipped/inconclusive; the CLI exited `0`, with no compiler errors or exception/GUI diagnostics. Source hashes match the original implementation. No GUIDs were invented, no existing metadata changed, and no inventory UI, resource effect, turn command, save migration, or subsequent M10 task is claimed complete.

**Review (2026-11-25):** The configured read-only `reviewer` invocation failed with provider HTTP `429` (`OpenAI Codex request failed for gpt-6.1-sol`; client request `9958c8a1-2c7c-4180-8a2d-3c7ec23e2919`). No retry or provider/model override was used. Lead completed explicit self-review of the same candidate against the criteria, the managed tests, and the subsequent 30 executed Unity EditMode cases, finding no material geometry, identity, or atomicity defect. No independent review verdict is claimed. Closure changes only the seven Unity-generated metadata files and this card; the validated implementation is unchanged.

---

## `M10.2` — Health cap, satiety, and consumable effects

**Status:** `Done` — 2026-11-25; bounded resources, tiered costs, effects, schema migration and scoped runtime validation accepted after independent review.
**Priority:** P1 by explicit owner continuation after M10.1
**Related contract:** sections 10, 19, 25, and 27.5.

**Rationale:** The bag matters only when carried resources create decisions. Health and satiety need one bounded, deterministic policy before item use, bag transactions, and route UI can reason about their outcomes.

**Current behavior:** `RunState` owns bounded `Health` and one `Satiety` resource, immutable persisted `ResourceRules`, and capped restoration accounting. `TurnResolver` samples the action-cost tier before effects. Automatic board food remains a temporary adapter; inventory ownership and manual consumable pickup are not activated.

**Expected outcome:** `RunState` has one authoritative `Satiety` value in `0..200`, initially `100`, and health in `0..100`. An action-cost policy samples satiety at command start (`1` at `<=100`, `2` above `100`). Pure, data-driven consumable effects resolve before the selected cost and report capped/wasted amounts.

**Scope:** Resource configuration/invariants, `Food`->`Satiety` domain migration, health cap, cost policy, item-effect definitions/registry, effect events, terminal ordering, run DTO migration for resources, explicit resource/effect command scenarios, and a temporary adapter preserving automatic board-food behavior until M10.5. Replay-rules/version/hash expansion is required only after M9.7 acceptance.

**Non-goals:** No bag integration, manual consumable pickup, inventory UI, quick use, spoilage, buffs, combat stats, or balancing a large item catalogue.

**Dependencies:** `M10.1`, `M3.5`, and accepted O-002/O-009.

**Allowed file area:** Core State/Resources/Items/Turns/Persistence, legacy automatic-food adapter, focused presentation labels, migration fixtures, and tests.

**Acceptance criteria:**

- health and satiety cannot leave their configured ranges;
- at command start satiety `100` selects cost `1` and `101` selects cost `2`;
- eating from `100` to `150` applies the already-selected cost `1`, while the next accepted action selects `2`;
- rejected commands and rejected effects change nothing;
- excess heal/satiety is reported as waste and never stored above cap;
- starvation/exit priority still follows O-002;
- runtime has no synchronized duplicate `Food` and `Satiety` fields;
- legacy run saves migrate deterministically and current no-bag play remains functional through the temporary adapter.
- explicit command scenarios assert satiety, health caps, selected cost tier, and consumable effects; after M9.7 acceptance, replay captures all renamed/new fields and rejects omitted required contributions.

**Test plan:** Boundary table for health/satiety/cost, effect-before-cost sequences, starvation/exit, rejected actions, caps/waste events, schema round-trip and legacy migration, explicit multi-turn resource scenarios, plus M3 turn regression. Add replay/version/hash divergence coverage only after M9.7 acceptance.

**Save and compatibility impact:** New run schema maps old `food` to clamped satiety and adds explicit configuration/version semantics. Invalid legacy values produce a controlled migration result; profile save is unchanged.

**Required handoff:** Resource transition table, exact event chronology, old→new DTO mapping, and proof that one runtime owner replaced `Food` rather than shadowing it.

**Implemented boundary (2026-11-25):** `ResourceRules` versions configurable health/satiety caps, the normal threshold and both costs; defaults are `100`, `200`, `100`, `1`, `2`. New production runs still start with `100` satiety. `ResourceGain` reports requested/applied/wasted amounts without integer overflow. Immutable `ConsumableEffectDefinition` and `ConsumableEffectCatalog` restore one configured resource; unknown references and terminal/zero-resource runs reject without mutation. The automatic movement/collect/cache adapters share this effect contract until M10.5. First aid still requires a conscious interaction and rejects at full health; partial healing reports waste. No bag ownership, new item-use command, UI inventory, content distribution, scene, prefab, package, or profile changes are introduced.

| Pre-command resources / request | Applied effect | Selected cost | Final state |
| --- | --- | --- | --- |
| Satiety `100`, automatic food `50` | Satiety `+50`, waste `0` | `1` | Satiety `149`; next accepted command selects `2` |
| Satiety `101`, Wait | None | `2` | Satiety `99` |
| Satiety `199`, reward `int.MaxValue` | Satiety `+1`, waste `int.MaxValue - 1` | `2` | Satiety `198` |
| Satiety `200`, automatic reward `5` | Satiety `+0`, waste `5` | `2` | Satiety `198`; exact ground item consumed once |
| Health `95`, first aid `10`, Satiety `100` | Health `+5`, waste `5` | `1` | Health `100`, Satiety `99` |
| Health `100`, first-aid attempt | Rejected; no item removal | None | All state unchanged |
| Satiety `1`, move onto exit without reward | None | `1` | Starvation; no exit outcome |
| Blocked/stale command or unknown effect | Rejected | None | Resources, board, equipment and later phases unchanged |

**Event chronology:** The resolver validates the run/player and samples cost plus `SatietyAtCommandStart` before dispatch. An accepted move emits `EntityMoved`, optional plate/gate changes, then `ItemCollected` and `FoodRestored` for the automatic adapter, followed by `ActionCostApplied`, optional noise, and starvation before any exit. Accepted medical interactions emit `InteractionPerformed`, `ItemCollected`, `HealthRestored`, plate/gate changes if any, `ActionCostApplied`, optional interaction noise, then starvation. Tool actions retain their existing direct-effect/charge ordering and pay the same preselected cost once. The controller does not run later phases after an existing terminal result. `FoodRestoredEvent` retains its historical adapter type name but its `Amount` is applied satiety, with `Wasted` and `Requested`; it is not another run resource. HUD gains use applied amounts only, and visible resource/cost labels say `Satiety`. Existing serialized scene references such as `foodText` and authored food/source IDs remain unchanged.

**Persistence mapping:** The current writer emits standalone run schema `7`, with required `satiety` and versioned `resourceRules`, and no `food` field. Rules include both caps, threshold, normal cost and sated cost; current out-of-range values, missing/wrong-typed fields, unsupported rule versions and duplicate legacy fields are rejected rather than repaired. Historical schemas `1..6` retain their original DTO shapes: nonnegative `health` migrates to `min(health, 100)` and `food` to `min(food, 200)` under default rules; negative/corrupt values remain controlled failures. Run ID, seed, retained RNG, travel, tool instances, landmarks and selected board plan are preserved. Current Continue retains custom configurations exactly. Profile schema remains `2`, and tests use isolated temporary storage. The runtime has no `RunState.Food` property or synchronized Food/Satiety fields.

**Runtime validation:** Actual Unity `6000.3.21f1` reports passed **613/613** scoped domain/integration tests (`ResourceRules`, `RunState`, session, movement/interactions/tools, turn contracts/controller, persistence/storage, travel and existing inventory model), and **15/15** scoped PlayMode tests for HUD gains/waste, selected costs, rejection, animation parity, scene reload, Continue and terminal outcomes. A final preview-only wording correction passed **63/63** interaction cases. Final runs used `-nographics -silent-crashes`, with zero failed/skipped/inconclusive cases and no compiler/unhandled/GUI errors. The first broad EditMode attempt was not a full-suite pass: it exposed authoring and generator/content expectation failures. The unchanged fruit catalogs and generator fixtures were confirmed byte-identical to baseline; their broader content regressions were not repaired here. After the owner's scope correction, no authoring-window tests or graphical/pixel checks were rerun, and no full-suite or visual acceptance is claimed.

**Review and completion (2026-11-25):** The configured read-only `reviewer`, invoked without a model override, returned **PASS** with no material findings in the agreed runtime scope. It inspected the complete candidate, new files and actual reports, confirming pre-effect costs, rejection atomicity, capped feedback and versioned migration. Review did not run Unity or authoring tests. Final closeout changes only this card's acceptance metadata; subsequent inventory integration and outstanding broader content/authoring/visual gates remain separate.

---

## `M10.3` - Inventory persistence and RunState integration

**Status:** `Done` - 2026-11-26; scoped runtime validation and independent review passed.
**Priority:** P1
**Related contract:** sections 6, 16, 21.3–21.4, and 27.4/27.9.

**Rationale:** A carried item is a run resource. Versioned saves and explicit save/load scenarios must prevent duplication, loss, or changed layouts after Continue. Portable replay is not required to prove those invariants.

**Current behavior:** Every `RunState` owns an immutable inventory snapshot, trusted item/effect content and a monotonic revision. Run schema v8 persists instances, main-grid anchors and pocket references alongside all v7 fields; schemas v1-v7 migrate with empty containers and revision zero. Missing required content fails without substituting an older backup. No carrying command or production carried-item publication is active; portable replay remains deferred to M9.7.

**Expected outcome:** Every active run owns one empty-or-populated `InventoryState` and a monotonic inventory revision. Any accepted operation that changes inventory advances it, and every accepted `ManageInventoryCommand` advances it even when its final layout/actions are a no-op. Run DTO, validation, backup/recovery, and explicit round-trip scenarios preserve item instances, main-grid placements, pocket references, and revision using stable IDs only. Portable replay coverage is conditional on M9.7 acceptance.

**Scope:** Attach inventory to `RunState`; mapper/DTO/schema migration; load validation; unknown/missing item handling policy; explicit field/layout/revision scenarios; two-run isolation; save-boundary integration. Add a canonical hash/replay contribution only if M9.7 is already accepted. Old saves receive an empty backpack and pockets.

**Non-goals:** No bag/pickup/quick-use command, UI, mid-board snapshot, profile inventory, item transfer between profiles, or persistence of modal drafts.

**Dependencies:** `M10.1`, `M10.2`, `M3.10`, and accepted atomic persistence.

**Allowed file area:** Core State/Inventory/Persistence/Session, migration fixtures, and tests; Diagnostics only for an already accepted M9.7 extension. No scenes/prefabs.

**Acceptance criteria:**

- round-trip preserves every item instance, placement, pocket, revision, satiety, health, and separate tool slot;
- old run schema migrates with empty inventory without changing profile knowledge;
- load rejects overlap, out-of-bounds, duplicate placement, incompatible pocket, duplicate instance ID, and unknown required effect safely;
- two runs share no mutable inventory collection or instance;
- explicit round-trip scenarios check every authoritative inventory field and reject unknown save versions/IDs; after M9.7 acceptance, replay/hash coverage also detects each field change and rejects unknown diagnostic versions;
- repeating an already accepted no-op management payload with the old expected revision is rejected as stale and cannot consume another turn;
- failed write/replace recovers one coherent pre- or post-change state, never a mixed inventory.

**Test plan:** DTO round-trip matrix, legacy migration, corrupt/unknown ID fixtures, backup/crash injection, explicit item/layout/revision checks, two-run isolation, and repeated save/load with full inventory. Canonical diagnostic ordering/hash is additional coverage only after M9.7 acceptance.

**Save and compatibility impact:** New run schema. Profile schema is unchanged. Mid-board modal/draft state is intentionally absent; M9.1 must include committed inventory if it is implemented later.

**Required handoff:** Complete domain-to-DTO field map, migration/recovery matrix, explicit round-trip evidence, and redacted sample save with every container represented. Include diagnostic hash evidence only for an accepted M9.7 extension.

**Implemented boundary (2026-11-26):** `RunState.TryCommitInventory` validates a complete layout at the expected revision before mutation and advances exactly once, including an accepted no-op. Stale, invalid, terminal/zero-resource and exhausted attempts are free and unchanged. Restore validates before mutation without advancing the saved revision; new-run reset starts empty at zero. Immutable `InventoryContent` supplies trusted items/effects and defaults to empty until carried content is explicitly integrated. Schema v8 gives each unique instance exactly one grid/pocket owner; tool slots, resources/rules, travel, RNG, landmarks and pinned plans remain separate and retained. Unknown content fails closed rather than dropping items, rewriting saves or returning an older empty backup. Atomic store, checkpoint ownership and profile format are unchanged.

**Field map and compatibility evidence:** [M10.3 Inventory Persistence](Testing.md#m103-inventory-persistence) documents every domain/DTO field, revision semantics, caller-supplied content, the v1-v8 migration/recovery matrix and a complete synthetic save with every container. Focused Unity validation passed **327/327** runtime EditMode cases plus **3/3** real-scene Continue/terminal PlayMode cases, headless with no failed/skipped/inconclusive cases or compiler/unhandled errors. No authoring-window, graphical/full-suite or future command/turn/replay validation is claimed. M10.4 remains Deferred.

**Review and completion (2026-11-26):** The configured read-only `reviewer`, invoked without a runtime model override, returned **PASS** with no material findings. It inspected the complete diff, new sources/metadata and actual final XML, including revision/no-op/stale semantics, exact ownership, retained v7 fields and missing-content no-fallback. Scope/baseline protection and the four Unity-generated metadata GUIDs passed integrity checks. Final closeout changes only this card's acceptance metadata; no new implementation card or broader release/human gate is activated.

---

## `M10.4` — Atomic one-turn backpack session

**Status:** `Done` - 2026-11-26; scoped runtime validation and independent review passed, with the broader-probe limitation recorded below.
**Priority:** P1
**Related contract:** sections 10, 18, 21.2, and 27.7.

**Rationale:** Charging separately for opening and using would make a berry irrationally expensive, while unlimited actions would let the player heal and eat without enemy response. One atomic session with a two-action budget creates a clear tactical compromise.

**Current behavior:** `ManageInventoryCommand` validates and commits zero to two ordered Use/Discard actions plus the exact survivor layout through the existing resolver/controller. An accepted no-op also advances the revision and pays once. The detached draft and minimal modal test/debug adapter use the shared gate and ordered event presentation. No production carried items, B/grid/hotbar UI, pickup or quick-use path is activated.

**Expected outcome:** `ManageInventoryCommand(expectedRevision, actions[0..2], finalLayout)` validates a complete draft and atomically commits up to two ordered `Use`/`Discard` actions plus arbitrary repacking. Any accepted finish—including no-op—advances the inventory revision exactly once, costs exactly one turn/resource payment, and triggers one hostile/environment phase.

**Scope:** Command/result/events, draft DTO separate from authoritative state, full prevalidation, use/discard effect ordering, permanent discard, final-layout commit, stale revision handling, resolver/controller integration, and a minimal test/debug presenter. Final art and HUD belong to M10.7.

**Non-goals:** No quick-pocket modifier, ground pickup, drop-to-ground, third action, per-drag turn cost, partial commit, persisted draft, or pause-time item use.

**Dependencies:** `M10.3`, `M3.5`, `M3.6`, and accepted O-009.

**Allowed file area:** Core Inventory/Items/Turns/State, minimal Presentation/Inventory adapter, tests, and only explicitly allowlisted UI assets.

**Acceptance criteria:**

- zero, one, or two ordered `Use`/`Discard` actions are legal; a third is rejected before mutation;
- any number of valid moves between grid/pockets is included without extra turns or action-budget spend;
- accepted finish produces one turn, one selected satiety cost, and one enemy/environment phase;
- accepted no-op finish advances the revision; resubmitting the same expected revision is stale and free rather than a second paid turn;
- stale revision, invalid effect/target, invalid layout, duplicate action, or rapid resubmit applies nothing and costs nothing;
- discarded carried items are destroyed and do not appear in `BoardState`;
- quick use cannot be attached, and newly pocketed items are unavailable until the command fully resolves;
- explicit command scenarios assert ordered effects and the final layout; portable replay parity is added only after M9.7 acceptance.

**Test plan:** EditMode action/layout cross-product, ordering/caps/starvation, stale/invalid atomic rollback, no-op finish, discard destruction, and explicit multi-turn inventory scenarios; replay/hash only after M9.7 acceptance. PlayMode modal input lock, rapid submit, one enemy phase, and animations disabled.

**Save and compatibility impact:** Only the committed post-turn inventory is saved. Drafts are never saved. Existing M10.3 schema should not change unless events require a separately justified version.

**Required handoff:** Command payload, validation/commit chronology, state-before/state-after examples for all action mixes, proof of one hostile phase, and complete rejection matrix.

**Closed writes (project-relative):** `Assets/Scripts/Core/Turns/Contracts/{ManageInventoryCommand.cs,InventoryEvents.cs,CommandRejectionCode.cs}`, `Assets/Scripts/Core/Turns/Resolution/{TurnResolver.cs,TurnResolver.Inventory.cs,InventoryDraft.cs}`, `Assets/Scripts/Presentation/Runtime/{InventorySessionPresenter.cs,CommandPresentationPipeline.cs,BoardEventPresenter.cs}`, `Assets/Tests/EditMode/{InventoryTurnTests.cs,CommandPresentationPipelineTests.cs}`, `Assets/Tests/PlayMode/InventorySessionPresentationTests.cs`, `Docs/Testing.md` and this roadmap. Only seven new source/test assets receive Unity-generated metadata; no scenes, prefabs, existing metadata, assemblies, packages, settings, production content or save format changes.

**Implementation and evidence (2026-11-26):** The resolver prevalidates every action and required effect, projects capped resource accounting locally, and checks exact survivor ownership/geometry before any mutation. It commits one revision, applies ordered effects, emits action facts plus one final-layout event, then charges the preselected cost once. Existing terminal/hostile/environment/planning rules remain the sole turn pipeline. The minimal adapter has only Finish as its normal exit, independent Inventory input ownership, stale rebase, rapid-submit blocking and lifecycle disposal. [Payload, chronology, action-mix examples and rejection matrix](Testing.md#m104-atomic-backpack-session) include the exact existing-v8 save boundary and validation limits.

**Runtime validation:** Final scoped Unity tests passed **454/454** EditMode and **10/10** required PlayMode cases, headless with no failed/skipped/inconclusive cases or compiler/unhandled diagnostics. Actual Shambler opportunity, starvation, cap/waste, next-turn cost tier, full rejection atomicity, draft/payload isolation, pocket swaps, existing-v8 recovery, modal/pause/disposal/rapid Finish, both animation modes and real Continue are covered. A broader presentation probe remains **12/14**, not PASS: two unchanged tests expect 109 after a legacy reward whose unchanged accepted value is 5, giving 104. Their fixture and catalog/composer bytes match baseline; no baseline A/B test or unrelated assertion repair is claimed. No authoring-window/full-suite/graphical/replay or human-gate acceptance is inferred. M10.5 remains Deferred.

**Review and completion (2026-11-26):** The configured read-only `reviewer`, invoked without a runtime model override, returned **PASS** after receiving the complete candidate, new files, acceptance criteria, actual required-scope reports and the explicit 12/14 broader-probe limitation. It reported no material findings. Exact write-scope/baseline and seven Unity-generated metadata GUID checks passed. Final closeout changes only this card's acceptance metadata; it does not activate pickup, quick use, final inventory UI or a broader release/human gate.

---

## `M10.5` — Ground pickup decision and atomic board-to-run transfer

**Status:** `Done` (2026-11-27); scoped validation passed and final independent review returned `PASS` with all four findings resolved.
**Priority:** P1
**Related contract:** sections 6.4, 9, 10, 21.2, and 27.6.

**Rationale:** A reward should create `use now versus carry versus leave`, not automatic consumption or silent loss when the bag is full. The move and decision must still be one atomic turn so no modal can pause the resolver after partial mutation.

**Current behavior:** Production entry opens a free pre-command `Use now` / `Store` / `Leave` modal. One composite validates the exact movement/interaction/tool, ground identity, inventory revision and transient board pickup sequence before effects. Successful Store retains the same instance in an explicitly selected anchor; Leave preserves the same ground item. Final cache work uses the same decision without a raw resource bypass. Tools remain separate equipment.

**Expected outcome:** Entering a consumable tile presents `Use now`, `Store`, or `Leave` before final command submission. Item-producing interactions such as a shovel cache use the same decision within their interaction command. The accepted composite command either uses/removes, stores/removes, or leaves the exact same ground instance. Tool pickup continues to use M5.6's separate equipment flow.

**Scope:** Pickup query/options and availability reasons, move- and interaction-based composite payloads, placement choice/preview, all-or-nothing BoardState-to-RunState transfer, entry-trigger behavior, M5.5 cache-adapter migration, removal of the legacy automatic-food path, presentation modal, and explicit command/event scenarios. Replay integration is conditional on M9.7 acceptance.

**Non-goals:** No automatic best placement, drop-to-ground, bag rearrangement during pickup, multiple ground items on one cell, shopping, crafting, or tool storage in the bag.

**Dependencies:** `M10.4`, `M5.1`, `M5.6`, and the M10.2 temporary adapter, which this card removes.

**Allowed file area:** Core Board/Interaction/Items/Inventory/Turns, Presentation Pickup/Inventory, legacy food adapter removal, tests, and explicit UI assets. The owner separately approved the production Continue-menu adapter/lifecycle tests and existing bounded-solver/Check Board compatibility, without window changes or a new inventory planner.

**Acceptance criteria:**

- `Use now` remains available with a full bag when its effect is legal; `Store` is disabled/rejected without a legal placement;
- successful use/store removes exactly one matching board instance; `Leave`, cancel, invalid, or stale choice removes none;
- after `Leave` or no capacity, standing still does not prompt again; stepping off and re-entering does;
- the unchanged ground instance does not reroll on re-entry or reload;
- accepted movement and choice produce one turn/hostile phase; rejected composite command is free and leaves both states unchanged;
- carried discard still destroys rather than drops;
- a revealed shovel-cache reward follows the same choice, remains the same ground instance on `Leave`, and never restores a resource through a bypass;
- automatic food pickup no longer exists after this card, and O-003 transition is documented in handoff.

**Test plan:** EditMode every option with empty/full/fragmented bag, capped/illegal effect, leave/re-entry, stale IDs, transfer rollback, duplicate submit, and explicit transfer sequences; replay only after M9.7 acceptance. PlayMode prompt/input/re-entry/reload plus regression for tool pickup.

**Save and compatibility impact:** Uses M10.3 inventory and existing board-boundary persistence. If M9.1 exists, the same exact ground/carried instance transition must survive mid-board snapshot without duplication.

**Required handoff:** Option availability table, atomic transfer sequence, before/after entity identity evidence, O-003 migration note, and video/screenshots of leave then re-entry.

### Implementation And Validation - 2026-11-27

Owner continuation explicitly authorized this single next card. `GroundItemState`,
`GroundPickupCommand`, shared query/resolver and board-owned modal implement exact transfer,
free stale/invalid/cancel rejection, one preselected cost and one hostile opportunity.
Production new runs and save loading share trusted definitions for existing consumables.
No automatic placement/repack, drop, tool storage, quick-use or save-schema change was added.
O-003's automatic-food and cache compatibility adapters are removed; retained historical
content reward fields do not execute pickup. M9.1/M9.7 remain deferred.

Actual final scoped Unity checks: 488/488 runtime EditMode, 35/35 runtime PlayMode, 39/39
offline solver/backend compatibility checks and 1/1
noninteractive visual-evidence test, all without skipped/inconclusive cases. Camera-rendered
Leave/reentry screenshots retain the same concrete identity; details, option table, chronology,
identity matrix, failures/corrections and limitations are recorded in [Testing.md](Testing.md#m105-atomic-ground-pickup).
The owner separately authorized deleting only the interrupted test's generated scene/meta pair.
Initial review found menu-content loading, stationary retry and Escape/pause defects; the
Lead corrected them and added actual menu/handler/domain regressions. The owner authorized
the menu adapter and lifecycle-test scope extension. A second review confirmed those fixes
and found existing Check Board still relied on automatic food. The owner authorized five
solver/adapter/test paths; the Lead repaired trusted bindings, conscious Use/Leave search,
state copying and replay, then passed the scoped 39-case compatibility gate. No window tests
or new inventory planner were introduced. Final independent review returned `PASS` and
explicitly confirmed all four findings resolved; reviewed source/metadata hashes remained unchanged.
No existing scene/prefab, package, generator distribution or protected agent configuration
was changed. Full milestone and final player-facing bag UI acceptance remain later gates.

---

## `M10.6` — Quick-pocket composite turn

**Status:** `Done` (2026-11-27); required scoped validation passed and independent read-only review returned `PASS` without material findings.
**Priority:** P1
**Related contract:** sections 10, 18, 21.2, and 27.8.

**Rationale:** Side pockets are valuable because preparation avoids a separate bag turn. Allowing both pockets—or a pocket plus bag actions—before one enemy response would erase the tactical cost, so quick use must be one modifier on one ordinary command.

**Current behavior:** One transient pocket selection wraps Move, Wait, legal interaction/tool/equipment pickup, or an explicit ground-pickup decision. The sole resolver validates the complete proposal before consumption, applies the trusted pocket effect before primary events and one preselected cost, and commits inventory once even when Store fills the freed pocket. Final hotbar/key bindings remain M10.7.

**Expected outcome:** An optional `QuickItemUse` from either pocket may wrap one accepted non-inventory primary command. At most one item resolves, then the primary action/resource/hostile phases complete as one atomic turn. `Wait` supports intentional quick use without movement.

**Scope:** Command envelope/modifier, compatibility query for primary command types, validation and ordering, pocket removal/effect events, rejection atomicity, explicit composite-command scenarios, input selection, and minimal feedback. Replay/hash is conditional on M9.7 acceptance.

**Non-goals:** No two-pocket use in one turn, quick use with `ManageInventoryCommand`, free standalone use, automatic emergency consumption, action queue, or moving an item into a pocket and using it in the same bag turn.

**Dependencies:** `M10.4`, `M10.5`, `M3.5`, and accepted O-009.

**Allowed file area:** Core Turns/Inventory/Items/Interaction/Tools, Presentation HUD/Input, tests, and explicitly allowlisted UI assets; replay sources only for an already accepted M9.7 extension.

**Acceptance criteria:**

- exactly zero or one pocket item can accompany a supported primary command;
- accepted composite command produces one turn, one resource cost, and one hostile/environment phase;
- rejected/stale primary command consumes neither item, satiety, tool charge, nor turn;
- bag command, empty/ineligible pocket, duplicate submit, and two-item payload are rejected atomically;
- either pocket can be used on consecutive turns, and `Wait` is a legal primary action;
- explicit scenarios assert the exact pocket, item, effect, primary command, and resulting state; replay/hash parity is added only after M9.7 acceptance.

**Test plan:** Matrix of both pockets x supported primary commands x accepted/rejected/stale, two-item and bag incompatibility, starvation/exit/tool charge order, rapid input, explicit composite sequences, and PlayMode enemy-phase count. Add portable replay only after M9.7 acceptance.

**Save and compatibility impact:** No new persistent shape beyond M10.3. After M9.7 acceptance, new command tags require an explicit diagnostic-version update. Save boundaries contain only the completed result, never a pending modifier.

**Required handoff:** Supported-command matrix, exact event chronology, explicit unchanged-state rejection evidence, and proof that two quick items cannot resolve in one turn.

### Implementation Scope - 2026-11-27

Owner continuation authorized this single next card. Git root `D:/Repos/HallowBlaze`,
branch `M10/6/QuickPocketTurn`, clean baseline `6abda781ed906586f30a59d1b33627dc391e1dff`.
Closed write scope: new `QuickPocketCommand`, `QuickPocketQuery`, `TurnResolver.Quick`,
`QuickPocketPresenter`, their two runtime test fixtures and Unity-generated metadata;
existing `TurnResolver`/pickup partial, `GroundPickupQuery`, `BoardRuntime`,
`BoardEventPresenter`, `GroundPickupPresenter`, optional rejection-code declarations,
this roadmap and Testing. No scenes, prefabs, packages, settings, new planner or save shape.
The Lead implements and validates directly. Final scoped Unity 6000.3.21f1 checks passed
381/381 runtime EditMode and 46/46 runtime PlayMode, with no failed/skipped/inconclusive
cases. The tests include both pockets, 14 primary/ground-choice variants with invalidated
snapshots, malformed/two-item/nested payloads, exact rollback evidence, cost/caps/terminal
priority, actual hostile response in both animation modes, full-bag Store into the freed
pocket, cancellation/stale/lifecycle and existing v8 save boundaries. The supported matrix,
event chronology, explicit before/after scenarios and limitations are recorded in
[Testing.md](Testing.md#m106-quick-pocket-composite-turns). No authoring-window tests,
new inventory planner, portable replay format or final M10.7 UI acceptance were added.
Independent read-only review returned `PASS` without material findings. The Reviewer
confirmed primary/pocket atomicity, exact one-commit Store identity, pre-effect cost
sampling, retained equipment/entry rules and modal-selection lifecycle. Reviewed source
and metadata hashes remained unchanged; only acceptance records were updated afterward.

---

## `M10.7` — Backpack, hotbar, and route-context UI

**Status:** `Planned`; owner-approved child `M10.7a` has a technically validated candidate. Full route-knowledge integration and the parent acceptance remain blocked on `M8.4`/`M8.5` and human validation.
**Priority:** P1
**Related contract:** sections 7.5, 18, 22, and 27.7–27.9.

**Rationale:** Spatial rules only create useful decisions when capacity, action budget, quick access, and route knowledge are legible before commitment. UI must expose the domain contract without becoming another owner of item state.

**Current behavior:** The M10.7a candidate provides the PC bag, bottom hotbar, shared pickup placement and available current-run/route context. Historical observations, fixed-source knowledge and final human acceptance remain missing; the full parent is not accepted.

**Expected outcome:** `B` opens a modal draft for the `3×3` bag and two pockets; `Finish` clearly communicates its one-turn cost and `0/2..2/2` action budget. The bottom HUD order is `Left pocket | Tool slot 1 | Tool slot 2 | Right pocket`. Pickup, quick use, discard confirmation, invalid placement, caps/waste, and route context are readable without relying on color alone.

**Scope:** Final PC input/focus, bag/pocket grid and footprint preview, use/discard/action counter, confirm/error states, hotbar, quick-use selection, pickup placement, satiety/health/cost display, and route-choice panel showing length, rumor/history, capacity, pockets, and tool charges. Preserve the Day transition with all gameplay HUD hidden.

**Non-goals:** No final mobile layout, controller radial menu, drag physics as game logic, automatic packing, optimal-route score, full art polish, or new inventory rules.

**Dependencies:** `M10.4`–`M10.6`, `M3.6`, `M8.4`, `M8.5`, and accepted PC reference platform O-004.

**Allowed file area:** Presentation Inventory/HUD/Atlas/Input, required scenes/prefabs/assets under a closed allowlist, localization, and PlayMode tests. Domain changes require returning to the owning M10 card.

**Acceptance criteria:**

- UI is a projection/draft and cannot mutate authoritative inventory before accepted commit;
- all placements/actions and their costs are understandable by keyboard/mouse, with non-color signals and disabled animations;
- no-op `Finish` still warns/costs one turn; stale/invalid commit returns to a coherent state;
- the bag and route UI warn when the projected accepted command would reach starvation after all allowed item effects and the selected cost;
- quick-use selection permits one pocket and never appears for bag command;
- hotbar uses generic tool slots rather than hard-coded axe/shovel labels;
- route choice simultaneously exposes current need/capacity and atlas rumor/history/length without recommending one answer;
- Day screen displays only `Day N` and no health/satiety/tool/pocket HUD.

**Test plan:** PlayMode focus/input/modal/rapid-submit/reload/resolution matrix, non-color/animation-disabled checks, representative window sizes, keyboard/mouse smoke, route-panel states, and short moderated comprehension test.

**Save and compatibility impact:** UI stores no gameplay state. Settings may persist accessibility preferences only; bag drafts and selection/focus never enter run/profile saves.

**Required handoff:** Screenshots/video of empty/full/invalid/two-action/pickup/quick/route states, input map, accessibility checklist, and mapping of every displayed value to its domain query/event.

### `M10.7a` - Usable Inventory UI And Available Route Context

**Status:** `Active` - technical candidate validated and independently reviewed; owner UI/comprehension acceptance pending (2026-11-29).

**Owner decision (2026-11-29):** Deliver the bag, bottom hotbar and pickup UI now, together
with available current-run/route context. Do not advance or implement M8.4/M8.5, fabricate
resource observations/source knowledge, or declare the full M10.7 accepted. Their dependencies
and the prior M8.5 ordering decision remain unchanged.

**Baseline:** Git root `D:/Repos/HallowBlaze`, branch `M10/7/BackpackHotbarAndRouteUI`,
clean `HEAD 50bb7d739c2eebff91395f8d0d929621adfc981d`.

**Closed write scope:** New presentation `InventoryUiModel`, `InventoryScreenPresenter`,
`InventoryUiPresentationTests` and their Unity-generated metadata. Existing bag/quick/pickup
presenters, `BoardEventPresenter`, `ToolHudPresenter`, `PcInputBindings`, `GameManager`,
`AtlasScreenController`, owning inventory/atlas/HUD/lifecycle PlayMode tests and these two
owning docs. No Core/domain, persistence, scenes/prefabs, content, packages/settings or
protected agent configuration changes. Existing assets supply sprites through a read-only adapter.

**Delivery:** B opens a one-turn 3x3 draft with two pockets, exclusive focus, projected
resources/cap waste, visible 0/2..2/2 budget, Use, confirmed permanent Discard, placement
preview and Finish. Escape never grants a free bag close. The bottom hotbar orders Left,
Tool 1, Tool 2, Right, with one quick selection and separate B. The same grid presents
conscious Use/Store/Leave/Cancel pickup. Atlas shows known route length/clue, current
resources/cost, free bag cells, pockets and generic tool charges; historical observations
remain Unrecorded and fixed sources Unknown. No route recommendation or future-loot promise.

**Acceptance:** Scoped runtime and lifecycle tests, native keyboard/mouse focus, responsive
geometry and graphics evidence, independent review, then explicit owner UI/comprehension
feedback. Human results and complete route-history/source states must not be inferred from
automated technical checks.

**Technical evidence (2026-11-29):** Unity 6000.3.21f1 noninteractive D3D11 PlayMode
`ui-play-final-r4.xml`: 87/87 passed, zero failed/skipped/inconclusive. Includes the
27 new inventory UI tests, full owning atlas/HUD suites, existing quick/bag/pickup and
ordered presentation regressions, actual production Day/Escape/layout/Continue/menu/pause,
and the contextual key-hint contract. Real raster evidence covers empty/full/invalid/
two-action/pickup/quick/route states and desktop/short/portrait geometry. No authoring-window
tests ran. [Testing](Testing.md#m107a-pc-inventory-ui-and-available-route-context) contains
the input/value ownership map, screenshot paths, earlier failed probes and the separate
93/97 broader legacy-fixture result; the latter is not claimed PASS. Run/profile schemas
remain 8/2. Human comprehension feedback and all parent dependency gates remain pending.

**Review corrections:** The first independent review required four fixes: preventing
Space-confirm from becoming a second Wait, including frozen quick restoration in pickup
cap/waste preview, reserving full short-window atlas detail rows, and allowing overlapping
1x2 anchor movement. Re-review closed these four and required independent starvation
feedback, an explicit persistent Store target independent from hover, and a quick-aware
hotbar warning. All seven corrections have focused regressions and are covered by the
final 87-case gate, including narrow feedback rasters. A third review closed those seven
and required separating hotbar native Submit from walking Space. Pointer-only hotbar
buttons preserve mouse and B/1/2 while ignoring menu Submit; both event orders and the
post-Finish frame have focused regression coverage. Frame retention belongs to the GUI
boundary, preserving programmatic pickup callers. Final independent read-only review
returned PASS on 2026-11-29 and explicitly closed all eight material findings. All 19
candidate hashes remained unchanged during review; only acceptance metadata changed
afterward. The technical candidate may be published with human acceptance PENDING;
neither this child nor the full M10.7 is declared Done.

**Owner UI feedback and focus follow-up (2026-11-29):** The owner reported that the flow
works, but the last pickup control was retained only within a board and reset on the next
map. The final approved behavior is `Use now` initially focused on every pickup opening,
superseding the earlier run-wide preference proposal. No preference is stored; navigation
inside an open modal remains deliberate, unavailable Use has neutral grid focus and Store
never inherits an anchor. No naming, domain, persistence or shared-menu change is included.
Clean follow-up baseline: `ee7fdda4318150b187c88a6bb4ccd87d3b8df170`,
branch `M10/7/UiAcceptance`; exact four-file scope is inventory screen, owning UI fixture
and these two docs. Initial review identified reentrant focus initialization after animated
Store; guarded refresh and ownership-aware activation correct that path without changing
shared menu code. Focused regressions cover reopening, actual Leave/reentry, animated Store,
unavailable Use and blocked external focus. Final owning UI/pickup plus production lifecycle
PlayMode gate passed 46/46 with real raster checks and a clean log, including no reentrant
selection errors. Independent read-only re-review returned PASS on 2026-11-29, explicitly
closing the animated Store finding. All four candidate hashes remained unchanged during
review; only acceptance records changed afterward. This feedback is not full parent M10.7
acceptance and does not waive M8.4/M8.5 or activate M10.8.

---

## `M10.8` — Inventory content, economy integration, and release gate

**Status:** `Deferred`
**Priority:** P0 M10 gate
**Related contract:** sections 2, 3, 7, 17, 19, 22, 25, and 27.

**Rationale:** Correct inventory code can still make the game slower, encourage obsessive cleanup, or trivialize route decisions. M10 succeeds only if the complete economy creates understandable trade-offs and preserves the logic-first identity.

**Current behavior:** Individual M10 systems may pass focused tests, but there is no representative item set, route supply tuning, complete migration/scenario gate, or evidence that players use the bag and atlas as intended.

**Expected outcome:** A small data-driven content set and controlled route supply produce food-versus-healing and carry-versus-use choices. Full automated validation, smoke, migration/recovery, and comparative playtests yield an explicit `Accept`, `Revise`, or `Remove/Defer` decision for M10.

**Scope:** Representative items (including `1×1` berries, `1×2` drink, medicine, at least one elongated quick item, and one intentionally weak but legible item), supply budgets/variation, fixed-source/tool interaction regression, full tests, performance/accessibility, and 8–12 observed sessions compared with the no-backpack baseline.

**Non-goals:** No large loot catalogue, rarity treadmill, crafting, shops, combat weapons, permanent inventory upgrades, telemetry upload, or content expansion before the gate passes.

**Dependencies:** `M10.1`–`M10.7` and accepted M8/M10 gate inputs.

**Allowed file area:** First tests/docs/config/GameData; production fixes are separate child tickets with closed allowlists and independent review.

**Acceptance criteria:**

- zero known duplication/silent-loss paths and no P0/P1 defects;
- full EditMode/PlayMode, explicit command scenarios, save migration/recovery, generator supply, fixed-source, and deterministic batch gates pass twice; replay/hash joins the gate only if M9.7 is already accepted;
- caps, cost tier, pickup, two-action bag budget, quick-use limit, and one-hostile-phase atomicity match section 27;
- route rumors never lie and observed ranges are not mistaken for guarantees;
- testers make at least some route choices from current health/satiety/capacity plus atlas knowledge;
- observed behavior shows less compulsion to clear every board and no dominant “always overeat/always hoard/always discard” policy;
- session length and interaction time remain acceptable relative to the no-backpack baseline;
- the owner records `Accept`, `Revise`, or `Remove/Defer` with evidence.

**Test plan:** Complete automated suites twice, 10,000-seed supply/softlock gate, old-save migration and crash recovery, full PC smoke, accessibility/input matrix, explicit resource/inventory command sequences, and pre-scripted comparative playtests with behavioral observations rather than preference-only surveys. Add replay divergence injection only after M9.7 acceptance.

**Save and compatibility impact:** Validate upgrade from the last supported pre-M10 schemas and all intermediate M10 schemas; backup/recovery is mandatory. Failure may disable/retire the active run only through an explicit safe policy and must never erase the profile/atlas.

**Required handoff:** M10 release report, item/supply registry, all exact test results, migration matrix, unresolved defects, anonymized playtest observations, comparison to no-bag baseline, and final owner verdict.

### M10 gate

M10 is complete only after `Accept` of `M10.8`. A technically functional bag is not sufficient: the feature must improve route/resource decisions without item loss, hidden action costs, excessive session friction, or erosion of the game's knowledge-first progression.

---

# Rejestr decyzji blokujących

| Decyzja | Najpóźniej przed | Działanie Coordinatora |
| --- | --- | --- |
| O-001 — atlas fiction/ownership | `M8.6` final narrative and `M8.7` summary | agree with the owner, then update the contract and player-facing text |

O-002, O-003, O-004, O-005, O-006, O-007, O-008, and O-009 are resolved in `GameDesignContract.md` for their stated scopes and are not execution blockers. A card may reopen one only through an explicit product decision; it must not keep a stale “unresolved” status.

### Rationale — dlaczego decyzje mają deadline

`Open` nie oznacza „agent wybierze rekomendację, gdy dojdzie do kodu”. Deadline zatrzymuje kartę przed utrwaleniem nieuzgodnionej semantyki, a jednocześnie nie blokuje niezależnych fundamentów.

# Kolejka wykonawcza

Dated Pending statements in the historical closeouts below retain their original evidence,
not the current gate status. M4.9 and M6.6 are Done with owner-recorded Proceed on 2026-11-12;
their limited-sample acceptance does not invent participant scores or activate another card.

M0, M1, and M2 are complete; M3.1-M3.12 are `Done`. The M3.6 umbrella and M3.6.3 were accepted on 2026-10-08 with owner-confirmed PC smoke and final independent review. M3.9.14 and M3.9 were accepted for PoC by the owner on 2026-10-13 without a measured prediction claim; reduced M3.10's automated scenario gates are complete. M3.11 and all thirty-two children were accepted on 2026-10-14 with full EditMode `635/635`, production-focused PlayMode `39/39`, and owner-authorized combined-role self-review; [evidence](Validation/M3.11RouteAddress.md). M3.12 passed full EditMode `640/640` and graphics-enabled PlayMode `109/109` on 2026-10-14 and was accepted by explicit owner waiver of independent review after two native Reviewer invocations returned no response; no independent verdict is claimed. See its acceptance section above. The historical planning baseline was branch `feature/AddingBackpackPlan` at `87f135e8590b89d57ce84b225ce7d94fcf5e4e02`. M3.5 was implemented from the clean baseline `M3/TurnController` at `aec6486360cf6e8b789ac1b02fefe2ad0247079a`. M3.6.1 was implemented from the clean baseline `M3/RuntimeInputToPresentation` at `7083228c8889399299a2ad8cf957e0cd6cf9bcd8`. M3.6.2 was implemented from the clean baseline `M3/OrderedEventPresentation` at `36bfbdd145fb0e9350d849c3e64f7ebaea81e015`. M3.6.3 uses `M3/ProductionCutover` at `af030818d5de705968e26907139c435bc26ecd86`. Every new ticket still begins with its normal clean-worktree preflight.

The next safe sequence is:

1. retain the accepted `M4.9` and `M6.6` Proceed decisions of 2026-11-12. The owner accepts two external testers plus separate owner participation and waives further recruitment and missing protocol-specific measurements; no completed 5-8-person cohort or inferred score is claimed. The owner separately authorized M5.1/M5.2 solo work and then direct M5.3/M5.4/M5.5/M5.6/M5.7 implementation with Reviewer; all seven cards are Done. The owner subsequently authorized M6.1's authoring foundation, M6.2's single-boulder push, M6.3's plate/gate state, M6.4's production landmark and M6.5's offline solver before the planned human sessions. All five cards are Done. M6.1 received independent Reviewer PASS; M6.2/M6.3/M6.4/M6.5 used explicitly authorized combined-role self-review. M6.4 passed full EditMode 1199 tests plus the existing Explicit skip and graphics PlayMode 185/185; M6.5 passed focused 26/26 and full EditMode 1225 tests plus the existing Explicit skip. The owner then separately authorized solo M6.6: its technical preparation passed full EditMode 1237 tests plus the existing Explicit skip and graphics PlayMode 188/188, with self-review only. The later owner acceptance closes its human gate without changing those review attributions. No additional M4.9/M6.6 cohort is a remaining prerequisite. Future cards use the current Lead implementation and Reviewer/self-review policy in `AGENTS.md`;
2. retain the separate 2026-11-12 owner-directed M7 closeout, including `M7.8` and `M7.17`. Existing technical evidence and the accepted manual-check limitations remain as recorded; no additional human-test result is implied by closing M4.9/M6.6;
3. preserve the completed M7 repairs and the explicit `M7.21`/`M7.26` deferrals. Their risks and follow-up evidence requirements remain unchanged; leave the current Radio Tower board unchanged;
4. after the expanded M7 gate and a Proceed verdict from `M4.9`, complete the bounded stone-lure extension `M5.8`-`M5.11`: accept detailed rules, validate atomic throw/supply behavior, add shared aiming, then obtain the human prototype verdict. No earlier human gate or production rollout is waived. `M6.7` and `M6.8a/b` are Done. For the owner's editor priority, preserve delivered `M6.9e` shared authoring and the completed one-route sandbox, with owner-reported three-map travel acceptance on 2026-11-22. Historical `M6.9c/d` are consolidated scope, not duplicate implementation prerequisites. `M6.10a` is Done with explicit segment pools, equal-probability deterministic choice and old-save pinning; `M6.10b` pool editing/preview/travel is Done with owner usability acceptance on 2026-11-24. `M6.10c` live board/pool/route resource summaries and the delivered `M6.10` editor/sandbox scope are Done with technical verification, independent re-review PASS and owner acceptance on 2026-11-25. The hierarchy stays biome -> named routes -> stable segments -> generated, fixed or pooled authored content, never a route-wide pool. Preserve strict legacy landmark guards, isolation and the unresolved Check board TimeLimit as separate work. Complete practical editor tooling before bulk handcrafted M8 content; unrelated slice work is not blocked;
5. complete the no-backpack vertical slice through `M8.8`, preserving its playtest requirements and earlier M4.9/M6.6/M7 gates, then make the explicit M10 verdict. The stone prototype does not automatically become a production or vertical-slice acceptance requirement;
6. keep M10 deferred and last among planned milestones unless the owner explicitly changes that order; activate M9.7 only for an actual owner-approved bug-report workflow, independently of M10. Keep scent/wind `M9.8` last among optional ideas, not ahead of accepted work or an activated M10 because of its milestone number.

`M0.9` remains deferred by owner decision. No implementation agent performs external history rewriting, exposes historical values, or runs BFG without a separate explicit request.

### Rationale - why M4 can begin

Accepted M3.6 establishes one production gameplay authority, M3.7/M3.8 provide deterministic retained enemy behavior, M3.9 is owner-approved for PoC, and reduced M3.10 protects concrete turn scenarios. Accepted M3.11 supplies stable traversal/segment identity and compatible save state. Accepted M3.12 activates multi-board travel with the durable intro contract, providing the production address boundaries that M4 consumes. Its missing independent review is explicitly waived for this task only. Deferred portable replay is not a prerequisite.

M4.1 is accepted on 2026-10-14 with versioned independent RNG, compatible run schema v3, and full EditMode `657/657` / graphics PlayMode `111/111`. The owner authorized Lead-only implementation and acceptance for M4.1; no independent review is claimed.

M4.2 is accepted on 2026-10-14 with the immutable blueprint/configuration contract, generic item/source metadata, derived initial supply, and transitional state export. The owner separately authorized Lead-only implementation, validation, and self-review for M4.2; no independent review is claimed.

M4.3 is accepted on 2026-10-14 with a pure local-board validator, shared structural checks, explicit item/source catalog resolution, static topology/budget metrics, and current initial-intent safety checks. Focused EditMode `138/138`, full EditMode `795/795`, and graphics-enabled PlayMode `111/111` passed. The owner authorized combined Lead/Developer/Reviewer work for M4.3 only; this was self-review, not an independent verdict.

M4.4 is accepted on 2026-10-14 with the addressed single-candidate ordinary generator, blueprint-first production presentation, deterministic generic supply, and explicit legacy layout compatibility. Full EditMode `827/827` and graphics-enabled PlayMode `115/115` passed. The owner separately authorized combined Lead/Developer/Reviewer work for M4.4 only; this was self-review, not an independent verdict.

M4.5 is accepted on 2026-10-15 with bounded deterministic attempts, two validated authored fallbacks, explicit recovery diagnostics and request-requirement preservation under generation version 2. Full EditMode `857/857` and graphics-enabled PlayMode `117/117` passed. The owner's current autonomous instruction authorized direct implementation and self-review for M4.5 only; no independent verdict is claimed.

M4.6 is accepted on 2026-10-15 with repeatable daily/milestone seed gates, full histogram/failure diagnostics, per-segment and complete-edge resource evidence, and independent Reviewer PASS. The 10,000-board gate passed twice with identical hash, zero invalid/static-unreachable boards and 0% fallback usage against the predeclared 1% ceiling. Full EditMode passed 867 tests with only the intentionally Explicit milestone skipped; that milestone passed separately. Current production budgets and runtime are unchanged by M4.6.

M4.7 is accepted on 2026-10-15 with deterministic board-owned noise, atomic accepted-action emission, explicit command-based expiration and a shared hearing/debug footprint. Full EditMode passed 895 tests with the existing Explicit M4.6 milestone skipped; graphics-enabled PlayMode passed 120/120. Independent Reviewer returned PASS. Listener reaction was subsequently implemented in M4.8.

M4.8 is accepted on 2026-10-15 with latest-heard board memory, fixed Investigate opportunities, shared Shambler/Listener initiative and explicit authored runtime/display mapping. Full EditMode passed 921 tests with the existing Explicit M4.6 milestone skipped; graphics-enabled PlayMode passed 123/123. Independent Reviewer returned PASS across all reviewed implementation scopes. Direct Lead implementation followed the owner's current instruction; no Developer PASS is claimed. Published generation content and saves remain unchanged.

M4.9 started on 2026-10-15 from clean baseline `fb417dc6b12f484f8e329c383311e49e654683f1` on `M4/9/NoiseGate`. Protocol and test-only capture materials are ready with independent preparation Reviewer PASS, full graphics PlayMode 125/125 and final focused export 2/2. No human sessions have run and no Proceed/Revise/Stop result is claimed. That preparation did not authorize M5 or accept M4 from automated checks; the later owner-authorized M5.1 exception is recorded below. The human gate still requires moderated prediction/readability evidence.

M5.1 was subsequently completed on 2026-10-15 at the owner's request from clean baseline `c0431c142b7d4611dca1c7c29145af7d80a9fe9a` on `M5/1/CommonInteractionModel`, with direct Lead implementation and self-review only. The owner authorized correction of the diagnosed traversal fixture blocker. Final full EditMode passed 934 tests with the existing Explicit milestone skipped; full graphics PlayMode passed 134/134. The M5.1 card is Done; M4.9 remains Pending. No commit or push was performed.

M5.2 was completed on 2026-10-16 at the owner's explicit request from clean baseline `8e655acb78eef4aa0cbb581ff599156baa561f17` on `M5/2/ItemsItems`, with direct Lead implementation and self-review only. It adds two generic identity-bearing equipment cells, immutable definitions/instances, charge invariants, compatible run schema v4 and a read-only HUD. Full EditMode passed 951 tests with the existing Explicit milestone skipped; full graphics PlayMode passed 138/138. M4.9 remains Pending with no human result. No independent review verdict, commit, or push is claimed for M5.2.

M5.3 was completed on 2026-10-16 at the owner's explicit request from clean baseline `7de0b2b722b23cc3bc8046773ff20d678c6b78f2` on `M5/2/ItemsItems`, with direct Lead implementation and no Developer delegation. It adds exact tool decisions, shared preview/dispatch, atomic accepted charge/cost/noise events, stale/replay rejection and presentation through the existing picker. Full EditMode passed 987 tests with the existing Explicit milestone skipped; full graphics PlayMode passed 143/143. Independent Reviewer returned PASS for the domain, picker and runtime integration. Run schema v4 and production axe/shovel effects were unchanged by M5.3. M4.9 remains Pending. No commit or push was performed.

M5.4 was completed on 2026-10-16 at the owner's explicit request from clean baseline `1bce2b7625950af57ff914953e72d84c95d23f80` on `M5/4/Axe`, with direct Lead implementation and independent Reviewer PASS across domain, presentation and integration. Board-owned progress supports three manual actions or one charge-consuming axe action, with authored strength 1 versus 6 and exact Listener/UI noise identity. The observed axe-noise fact persists in profile schema v2; run schema v4 is unchanged. Full EditMode passed 1001 tests with the existing Explicit milestone skipped; full graphics PlayMode passed 152/152. M4.9 remains Pending with no human result. At that closeout, M5.5 remained Planned and required the later explicit owner request recorded below. No commit or push was performed.

M5.5 was completed on 2026-10-16 at the owner's explicit request from clean baseline `9505c75447a3d9c8a17f198de959699b95a6b6ed` on `M5/5/Shovel`, with direct Lead implementation and independent Reviewer PASS. Marked caches offer three manual actions or one shovel action, producing one identity-bearing reward before the transitional transfer and action cost. Explicit diggable ground supports a visible four-command pit that holds only a Shambler after actual entry; the observed trap fact persists in the profile. Full EditMode passed 1030 tests with the existing Explicit milestone skipped; graphics PlayMode passed 157/157. Run/profile schemas and published generators are unchanged. M4.9 remains Pending without a human result. At that closeout, M5.6 remained Planned and required the later explicit owner request recorded below. No commit or push was performed.

M5.6 was completed on 2026-10-16 at the owner's explicit request from clean baseline `9e1a6f0df5726b4d0eee81dd525afad18a2d10fa` on `M5/6/ToolPickUp`, with direct Lead implementation and independent Reviewer PASS. Conscious pickup fills the first free slot; full equipment requires a modal comparison and confirmed lossless exchange, preserving the old instance on the ground. Leave/cancel/stale/refusal are free, rapid input cannot duplicate the transfer, and food remains automatic under resolved O-003. Run schema v4 / profile schema v2 and published generators are unchanged. Full EditMode passed 1061 tests with the existing Explicit milestone skipped; graphics PlayMode passed 163/163. M4.9 remains Pending without human results. At that closeout, M5.7 remained Planned and required the later explicit owner request recorded below. No commit or push was performed.

M5.7 was completed on 2026-10-16 at the owner's explicit request from clean baseline `ceadef295a903f781f8fe718e7e2ae9669ab01cd` on `M5/7/FieldNotes`, with direct Lead implementation and independent Reviewer PASS. Three typed presented consequences record durable profile facts once before feedback; the reader exposes only recorded text/icons, with safe missing-content placeholders and separate input ownership. Death and a new run retain knowledge; explicit New Game resets it. Full EditMode passed 1069 tests with the existing Explicit milestone skipped; final graphics PlayMode passed 169/169. Run/profile schemas, generators and serialized scenes/settings remain unchanged. M4.9 remains Pending without human results. At that closeout, M6.1 remained Planned and required the later explicit owner request recorded below. No commit or push was performed.

M6.1 was completed on 2026-10-16 at the owner's explicit request from clean baseline `f81799c928fc3b015989ddf603a79092024e61b9` on `M6/1/ManualBoardSchema`, with direct Lead implementation and independent Reviewer PASS. Immutable authored templates, strict schema v1 loading, structural/tool-guarantee validation and final-segment assignments share the existing blueprint/state/address contracts. A separate five-day/eight-board sanity graph declares two tool-free outcomes without activating puzzle mechanics, rewards or outcome persistence. Final full EditMode passed 1108 tests with the existing Explicit milestone skipped; graphics PlayMode passed 169/169; final focused landmark cases passed 39/39. Published world/generators, run/profile schemas and scene/settings/package state are unchanged. M4.9 remains Pending without human results. At that closeout, M6.2 remained Planned and required the later explicit owner request recorded below. No commit or push was performed.

M6.2 was completed on 2026-10-17 at the owner's explicit request from clean baseline `8a2bf0339ab5cdb14948927f0e52d4a341bd27a9` on `M6/2/BoulderPushing`, with explicitly authorized direct implementation, validation and self-review only. The shared `push-boulder` interaction atomically advances player and one authored boulder, rejects blocked/stale commands for free, applies one ordinary action cost/noise and exposes new occupancy immediately to locked enemies/path queries. One grouped event synchronizes both views, including cancellation recovery; the Unity-authored prefab has no physics. Full EditMode passed 1140 tests with the existing Explicit milestone skipped; graphics PlayMode passed 174/174. Saves, published generators and scenes/settings/packages are unchanged. M4.9 remains Pending without human results. At that closeout, M6.3 remained Planned and required the later explicit owner request recorded below. No independent verdict, commit or push is claimed.

M6.3 was completed on 2026-10-18 at the owner's explicit request from clean baseline `06a7072a45a48f5287fe5947a8ea7b8274c8febb` on the existing `M6/2/BoulderPushing` branch, with direct implementation and self-review only. Explicit linked plate/gate terrain recomputes pressure and walkability inside occupancy mutations, records transitions before subsequent enemy opportunities and blocks retained steps without replanning. Per-plate pressure categories and per-gate All/Any rules are validated in both composers; two visual-only prefabs replay immutable snapshots and recover from cancellation. Full EditMode passed 1169 tests with the existing Explicit milestone skipped; graphics PlayMode passed 181/181. Run/profile schemas, published generators and scenes/settings/packages are unchanged. M4.9 remains Pending without human results; M6.4 remains Planned and requires separate authorization. No independent verdict, commit or push is claimed.

M6.4 was completed on 2026-10-20 at the owner's explicit solo request from clean baseline
`85d51e98c3e58e639832908853fe05e8618d0aac` on `M6/4/Landmark`. The production final-segment
radio tower combines existing rules with two cost-distinct outcomes, optional axe use and
tool-free fallback approaches. Run v5 durably pins template/variant and atomic outcome/arrival;
profile v2 records discovery through existing reconciliation. Full EditMode passed 1199 tests
with one existing Explicit skip; graphics PlayMode passed 185/185. Validation and review were
performed by the same agent under the owner's instruction, not an independent verdict.
At that closeout, M4.9 remained Pending without human results and M6.5/M6.6 remained Planned.
No commit or push was performed.

M6.5 was completed on 2026-10-21 from clean baseline `b97a337240d027d29ebd8a656fea827d9a6c20b8`
on `M6/5/BoardSolver`, Git root `D:/Repos/HallowBlaze`. After the local attempt failed compilation,
the owner authorized direct replacement, validation and self-review. The bounded offline solver
finds both real outcomes and the manual no-axe alternative, executes found decisions on fresh
owners and separates exhaustive failure from incomplete budget stops. Focused EditMode passed
26/26 and full EditMode passed 1225 tests with the pre-existing Explicit skip. No runtime, save,
content or M9.7 change was introduced; PlayMode was not rerun. No independent verdict is claimed.
At that closeout M4.9 remained Pending without human results; M6.6 remained Planned and needed
the later separate owner authorization recorded below.
No commit or push was performed.

M6.6 technical preparation was validated on 2026-10-21 from clean baseline
`b53ac61ea4b7dd5e89bd12b4e6e9af8c01d2605f` on `M6/6/CuratedVariants`, Git root
`D:/Repos/HallowBlaze`, under the owner's explicit solo instruction. Three curated variants,
addressed durable selection, all outcome/tool-free solver paths, production retry/Continue
coverage, desktop/portrait previews and isolated session boundaries are ready. Full EditMode
passed 1237 tests with the existing Explicit skip; graphics PlayMode passed 188/188; production
landmark cases passed 7/7. Review was self-review, not independent. The
[protocol and actual matrix](Validation/M6.6.md) recorded zero participants and Pending human
results at preparation; no human acceptance was claimed then. On 2026-11-12 the owner separately
accepted M6.6 and M4.9 with Proceed using two external testers and separate owner participation,
waiving further recruitment and unrecorded protocol measurements. No score or variant coverage
is reconstructed. This closure authorizes no M8 implementation. No commit or push was performed
as part of the original technical preparation.

# Zasada aktualizacji roadmapy

Po `Accept` Coordinator aktualizuje status karty oraz — tylko jeśli wynik zmienił faktyczne zależności — tę kolejkę. Nie dopisuje „przy okazji” nowej mechaniki do aktywnej karty. Nowe ustalenie projektowe najpierw trafia do `GameDesignContract.md` lub ADR, następnie do osobnej karty tutaj.

### Rationale — dlaczego roadmapa pozostaje żywa

Playtest może obalić hipotezę atlasu, intentów lub narzędzi. Roadmapa ma pozwalać zatrzymać inwestycję na bramce i zmienić kierunek jawnie, zamiast traktować pierwotną listę funkcji jak zobowiązanie niezależne od wyników.
