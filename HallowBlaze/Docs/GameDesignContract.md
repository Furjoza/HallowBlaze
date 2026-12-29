# HallowBlaze — Game Design Contract

| Pole | Wartość |
| --- | --- |
| Status | Żywy kontrakt; obowiązuje do jawnej zmiany |
| Wersja | 0.5 |
| Ostatnia aktualizacja | 2026-11-03 |
| Zakres | First playable vertical slice, multi-board route foundation, and the accepted-but-deferred inventory contract |

## 1. Cel dokumentu

### Decyzja

Ten dokument jest źródłem prawdy dla podstawowych reguł i obietnicy HallowBlaze. Opisuje nie tylko **co** ma zostać zbudowane, ale również **dlaczego** dana decyzja istnieje i jakie ma konsekwencje dla implementacji.

W dokumencie:

- **MUSI** oznacza wymaganie kontraktowe;
- **POWINNO** oznacza silną rekomendację, od której można odejść dopiero po podaniu powodu;
- **MOŻE** oznacza dozwolony wariant lub przyszłe rozszerzenie;
- liczby oznaczone jako konfigurowalne nie są jeszcze decyzjami balansowymi.

Status decyzji może być oznaczony jako:

- **Accepted** — obowiązuje w bieżącym zakresie;
- **Hypothesis** — ma zostać sprawdzona playtestem, lecz do tego czasu stanowi założenie implementacyjne;
- **Deferred** — świadomie odłożona poza vertical slice;
- **Open** — wymaga decyzji właściciela projektu przed zależnym zadaniem.

Jeżeli sekcja nie podaje innego statusu, jej decyzje mają status **Accepted** dla pierwszego vertical slice.

### Rationale — dlaczego

Lista funkcji bez uzasadnienia prowadzi do lokalnie poprawnych, lecz wzajemnie sprzecznych implementacji. Agent może na przykład poprawnie dodać `RunState`, ale nadal trzymać zdrowie także w `PlayerScript`, jeśli nie rozumie, że celem zadania jest uzyskanie jednego źródła prawdy niezależnego od cyklu życia sceny.

### Konsekwencje implementacyjne

- Każde zadanie `HB-xxx` MUSI wskazywać sekcję tego kontraktu.
- Karta zadania MUSI posiadać własne pole `Rationale`; samo ID zadania nie wystarcza.
- Agent nie może po cichu zmieniać decyzji kontraktowej w ramach implementacji.
- Odstępstwo wymaga aktualizacji kontraktu albo osobnego ADR w `Docs/Decisions/`.

## 2. Obietnica produktu

### Decyzja

HallowBlaze jest turowym survival-puzzlerem z strukturą roguelite. Gracz prowadzi kolejne wyprawy na północ przez stały świat, unika i manipuluje przewidywalnymi zombie, wybiera trasy na podstawie niepełnych wskazówek oraz stopniowo tworzy trwały atlas i dziennik wiedzy.

Krótka obietnica dla gracza:

> Każda wyprawa może się skończyć, ale poznany świat i zrozumiane reguły pozostają.

### Rationale — dlaczego

Obecna wersja oferuje głównie ruch od startu do wyjścia i losowe omijanie zombie. Sama większa liczba poziomów nie zmieni tego w pełnoprawną grę. Potrzebny jest powtarzalny proces podejmowania decyzji, w którym porażka przekazuje użyteczną informację do następnej próby.

Trwały atlas daje widoczny, materialny progres. Wiedza o systemach daje progres w głowie gracza. Te dwa rodzaje progresji mogą zapewnić regrywalność bez stałych premii do statystyk.

### Konsekwencje implementacyjne

- Każda większa mechanika POWINNA tworzyć decyzję, nową informację albo nowy sposób wykorzystania znanej reguły.
- Content, który jedynie zwiększa liczbę przeciwników lub długość drogi, nie realizuje obietnicy produktu.
- Pierwszy vertical slice MUSI zawierać co najmniej dwie wyprawy po tym samym świecie oraz zauważalną korzyść z wcześniejszego odkrycia.

### Walidacja

Po pierwszej śmierci gracz powinien umieć odpowiedzieć:

1. Co zachowało się na następną wyprawę?
2. Czego dowiedziałem się o świecie lub zasadach?
3. Jak ta wiedza wpłynie na mój kolejny wybór?

## 3. Filary projektu

### 3.1. Wiedza jest progresją

#### Decyzja

Mechaniki działają od początku. Odkrycie faktu nie odblokowuje reguły, lecz dokumentuje ją w atlasie lub dzienniku.

#### Rationale — dlaczego

Jeżeli przeczytanie notatki dopiero aktywuje interakcję, postęp staje się typowym systemem odblokowań. Jeżeli interakcja zawsze była możliwa, gracz może eksperymentować, formułować hipotezy i czuć, że sam rozumie świat.

#### Konsekwencje implementacyjne

- Fakty w profilu służą UI, narracji, podpowiedziom i statystykom.
- Resolver zasad nie może sprawdzać `discoveredFactIds` przed wykonaniem podstawowej interakcji.
- Sterowanie, podstawowy koszt tury oraz krytyczne informacje o dostępności akcji nie mogą być ukrywaną „wiedzą”.

### 3.2. Porażka zabiera wyprawę, nie odkrycia

#### Decyzja

Śmierć resetuje zasoby i pozycję wyprawy, ale zachowuje atlas, przebyte drogi i poznane fakty.

Wybranie `New Game` w menu głównym rozpoczyna natomiast nowy profil/kampanię i zastępuje zapisany atlas. Nie jest to ta sama operacja co rozpoczęcie kolejnego runu po śmierci.

#### Rationale — dlaczego

Pełny reset byłby sprzeczny z główną obietnicą. Zachowanie ekwipunku i statystyk osłabiłoby natomiast napięcie survivalowe. Rozdzielenie tych warstw pozwala jednocześnie odczuwać ryzyko i postęp.

#### Konsekwencje implementacyjne

- Profil i run MUSZĄ być osobnymi stanami oraz osobnymi zapisami.
- `StartNewRun()` nie może modyfikować profilu.
- `New Game` jest jawną operacją pełnego resetu profilu; stary profil i jego recovery backup nie mogą później przywrócić odkryć.
- Osobny dialog potwierdzający destrukcyjny reset MOŻE zostać dodany wraz z docelowym zarządzaniem profilami; w prototypie świadomy wybór `New Game` jest potwierdzeniem.

### 3.3. Przewidywalność przed refleksem

#### Decyzja

Niebezpieczeństwa mają proste, czytelne reguły, a zamiary zombie są widoczne przed ruchem gracza.

#### Rationale — dlaczego

Gra ma nagradzać analizę sytuacji, nie szybkie sterowanie ani zgadywanie niewidocznych rzutów. Śmierć powinna być możliwa do wyjaśnienia sekwencją znanych zasad.

#### Konsekwencje implementacyjne

- Ten sam stan i komenda MUSZĄ dawać ten sam rezultat.
- Intent pokazany graczowi nie może zostać potajemnie przeliczony po jego ruchu.
- Animacje i czas coroutine nie mogą wpływać na logikę.

### 3.4. Unikanie i manipulacja zamiast tradycyjnej walki

#### Decyzja

Podstawową odpowiedzią na zombie jest zmiana pozycji, kierowanie hałasem, blokowanie, zamykanie przejść i używanie terenu. Gra nie otrzymuje klasycznego systemu broni, DPS i punktów życia przeciwników w pierwszym vertical slice.

#### Rationale — dlaczego

Bezpośrednia walka przesunęłaby uwagę z łamigłówki przestrzennej na optymalizację obrażeń. Pośrednia kontrola przeciwników wykorzystuje istniejącą planszę i lepiej wzmacnia tożsamość gry logicznej.

#### Konsekwencje implementacyjne

- Narzędzia powinny zmieniać teren, czas albo zachowanie zombie.
- Nowy przeciwnik powinien wnosić nową regułę decyzyjną, nie tylko więcej HP lub obrażeń.
- Pułapki mogą unieruchamiać, opóźniać lub przekierowywać zombie; trwałe zabijanie nie jest potrzebne do MVP.

### 3.5. Małe, gęste plansze

#### Decyzja

Zwykłe plansze pierwszego vertical slice pozostają domyślnie w rozmiarze 8×8. Landmark może wyjątkowo użyć innego, ręcznie dobranego rozmiaru.

#### Rationale — dlaczego

Stały, kompaktowy obszar ułatwia objęcie sytuacji wzrokiem, przewidywanie intentów, automatyczną walidację oraz porównywanie poziomów. Powiększanie mapy co pięć dni wydłuża głównie chodzenie, niekoniecznie decyzje.

#### Konsekwencje implementacyjne

Trudność rośnie przez kombinacje reguł, topologię, teren, informacje i zasoby, a nie przez automatyczne dodawanie rzędu lub kolumny.

## 4. Terminologia domenowa

### Decyzja

| Termin | Znaczenie |
| --- | --- |
| Profil / kampania | Trwały zapis jednego atlasu i wiedzy między wyprawami |
| Atlas | Graficzna i danych reprezentacja odkrytego świata |
| Wyprawa / run | Jedna próba od południowego startu do śmierci albo finału |
| Dzień / etap | One committed journey along a world edge; it may contain multiple local boards and is numbered from 1 |
| Węzeł / node | Stałe miejsce na makromapie |
| Droga / edge | A directed connection between nodes that owns an ordered list of stable route segments |
| Odcinek drogi / route segment | One stable, addressable local-board position within an edge |
| Plansza / board | The local turn-based grid for one route segment; it is not itself a day |
| Tura | Jedna zaakceptowana akcja planszowa oraz wynikające z niej fazy |
| Landmark | Ręcznie zaprojektowany węzeł specjalny używający głównych zasad gry |
| Fakt | Trwale odnotowana obserwacja dotycząca mechaniki lub świata |
| Intent | Zablokowany, pokazany zamiar przeciwnika na następną fazę |
| Komenda | Dane opisujące świadomą próbę działania gracza |

### Rationale — dlaczego

Słowo „level” w obecnym kodzie oznacza jednocześnie dzień, numer sceny i stopień trudności. Przy atlasie prowadziłoby to do błędów, takich jak zwiększenie dnia przy ponownym ładowaniu sceny albo pomylenie miejsca świata z lokalnym układem planszy.

### Konsekwencje implementacyjne

- Nowy kod powinien używać nazw domenowych z tabeli.
- `level` może pozostać przejściowo w adapterze starego kodu, ale nie powinien wejść do nowych modeli.
- Day numbering starts at `1` and advances exactly once when a new route leg begins, never on scene load or between its local boards.
- A local board is addressed by stable edge and segment identity rather than by day or destination node alone.

## 5. Główna pętla gry

### Decyzja

Pętla wyprawy:

```text
wejście do miejsca
→ odczyt sytuacji i intentów
→ seria decyzji na planszy
→ dotarcie do wyjścia
→ ekran atlasu i obserwacja kierunków
→ wybór drogi
→ trwała aktualizacja atlasu
→ kolejny dzień lub finał
```

After `M3.12`, the route-leg loop supersedes the legacy assumption that every local board opens the atlas:

```text
arrive at a node/checkpoint
→ inspect the atlas and commit one outgoing edge
→ show Day N once, with the gameplay HUD hidden
→ resolve the edge's ordered local boards
→ intermediate exit advances to the next segment without route choice or day increment
→ final exit records the completed leg, reaches the destination node, and opens the atlas
→ choose the next edge or enter the finale
```

Pętla między wyprawami:

```text
śmierć
→ podsumowanie trasy i nowych odkryć
→ powrót do południowego schronienia
→ nowa wyprawa z nowymi zasobami i seedem
→ użycie zachowanego atlasu i wiedzy
```

### Rationale — dlaczego

Plansza zapewnia krótkoterminową taktykę, wybór drogi zapewnia strategię wyprawy, a atlas spina wiele prób w jedną historię poznawania świata. Każda skala dostarcza innego rodzaju decyzji.

### Konsekwencje implementacyjne

- Ukończenie planszy nie może samodzielnie przeładowywać sceny.
- `LevelFlowController` powinien koordynować zapis, mapę, wybór i następną planszę.
- Wyjście generuje wynik domenowy `ExitReached`, na który reaguje przepływ gry.
- The travel flow, not `BoardManager`, decides whether `ExitReached` advances to another segment or completes the edge.
- `Traversed` and destination `Visited` are committed only after the last segment, not when the route is selected.

### Walidacja

Gracz powinien umieć odróżnić:

- akcję w turze;
- ukończenie lokalnej planszy;
- upływ dnia wyprawy;
- rozpoczęcie nowego runu.

## 6. Model trwałości i własność stanu

### 6.1. Trzy warstwy stanu

#### Decyzja

| Warstwa | Przykładowa zawartość | Czas życia |
| --- | --- | --- |
| `ProfileState` | atlas, discovered facts, historical route observations, known fixed tool sources, statistics | wiele runów |
| `RunState` | health, satiety/legacy food, tools, carried items, reached checkpoint, active route leg, travel log | do śmierci lub zwycięstwa |
| `BoardState` | positions, obstacles, ground item instances, zombies, field effects | jedna plansza lub jej snapshot |

#### Rationale — dlaczego

Obecny stan jest rozproszony między `GameManager`, `PlayerScript`, komponentami obiektów i cyklem życia sceny. To pozwala na rozbieżność danych, podwójne aktualizacje oraz przypadkowe zachowanie zasobów przez `OnDisable`. Jawne warstwy przypisują każdej informacji jednego właściciela.

#### Konsekwencje implementacyjne

- UI, prefab i komponent widoku nie mogą być właścicielem stanu rozgrywki.
- Przeniesienie danych między warstwami wymaga jawnej operacji domenowej.
- Każda właściwość powinna mieć dokładnie jedno autorytatywne miejsce zapisu.

### 6.2. `RunState` — cel HB-010

#### Decyzja

`RunState` MUSI zawierać co najmniej:

- stabilne `runId` i `runSeed`;
- bieżący dzień oraz `worldNodeId`;
- zdrowie i jedzenie;
- dwa sloty narzędzi i ich stan;
- trasę bieżącej wyprawy;
- status `Active`, `Dead` albo `Won`;
- identyfikator lub snapshot aktywnej planszy, gdy wznowienie w jej środku zostanie wdrożone.

`M3.11` extends this historical HB-010 baseline with an optional `ActiveRouteLegState`, a structured edge-based travel log, and stable board addressing. `M9` later extends it with `InventoryState` and replaces the runtime `Food` concept with `Satiety`. These are migrations of one source of truth, not parallel copies.

#### Rationale — dlaczego

HB-010 nie jest „dodaniem kolejnej klasy z polami”. Jego celem jest uniezależnienie wyprawy od tworzenia i niszczenia obiektów Unity. Dzięki temu zmiana sceny, wyłączenie `PlayerScript` albo odtworzenie UI nie resetuje ani nie duplikuje zdrowia, jedzenia i ekwipunku.

#### Konsekwencje implementacyjne

- `PlayerScript` odczytuje stan i prezentuje zdarzenia; nie zapisuje własnej kopii zdrowia.
- `GameManager` może przejściowo wystawiać kompatybilne właściwości, ale deleguje je do `RunState`.
- Nowy run można utworzyć i przetestować bez sceny, prefabów i `MonoBehaviour`.
- Wartości początkowe są konfiguracją, a nie rozrzuconymi stałymi.

#### Walidacja

- Przeładowanie planszy zachowuje zasoby runu.
- `StartNewRun()` daje świeże zasoby.
- Dwa utworzone runy nie współdzielą modyfikowalnego ekwipunku.

### 6.3. `ProfileState` — cel HB-011

#### Decyzja

`ProfileState` MUSI zawierać co najmniej:

- ID i wersję definicji świata;
- statusy odkrycia węzłów;
- statusy odkrycia i przebycia dróg;
- trwałe notatki;
- `discoveredFactIds`;
- podsumowania i statystyki wypraw.

Structured route-resource samples and discovered fixed tool-source IDs belong here once `M7.4` and `M7.5` are implemented. They must not be encoded as free-form note strings or system-fact IDs.

#### Rationale — dlaczego

Profil materializuje główną formę metaprogresji. Oddzielenie go od runu sprawia, że operacje śmierci i restartu są bezpieczne z definicji, zamiast polegać na pamiętaniu, których pól nie należy wyzerować.

#### Konsekwencje implementacyjne

- Profil nie zawiera zdrowia, jedzenia, pogody ani aktualnych narzędzi.
- `StartNewRun()` otrzymuje profil do odczytu, lecz go nie czyści.
- Modyfikacje profilu są natychmiast zapisywane.

### 6.4. `BoardState`

#### Decyzja

`BoardState` jest jedynym źródłem prawdy dla lokalnej planszy i rozróżnia co najmniej:

- podłoże;
- przeszkodę;
- przedmiot;
- aktora;
- efekt pola.

#### Rationale — dlaczego

Collider mówi, co aktualnie znajduje się w scenie, ale nie jest dobrym modelem gry: zależy od klatki, włączania komponentów i kolejności animacji. Jawna siatka umożliwia deterministyczne reguły, walidator generatora, solver puzzli oraz testy bez Unity.

#### Konsekwencje implementacyjne

- `Physics2D.Linecast` nie rozstrzyga przyszłych zasad.
- `Transform` jest synchronizowany z modelem, a nie odwrotnie.
- Dwa podmioty nie mogą zajmować jednego pola, chyba że konkretna warstwa jawnie na to pozwala.
- A ground item remains owned by `BoardState` until an accepted atomic transfer or use removes that exact instance.
- Discarding a carried item destroys it; it does not silently create a new ground entity.

### 6.5. Śmierć, restart i zapis

#### Decyzja

- Śmierć najpierw utrwala zmiany profilu, a potem zamyka run.
- Nowa wyprawa resetuje `RunState` i pozostawia `ProfileState`.
- `New Game` z menu głównego tworzy nowy `ProfileState`; `Continue` wczytuje istniejący profil i aktywny run.
- MVP wznawia grę bezpiecznie pomiędzy planszami lub z ekranu mapy.
- Zapis środka planszy jest rozszerzeniem po stabilizacji resolvera.
- Pełny reset profilu jest jawną opcją `New Game`, odrębną od restartu wyprawy.

**Continue clarification (2026-11-11):** Continue is available only for a valid active saved
run. Reaching the destination finalizes Won, saves the profile summary and deletes the ended
run save; Continue is then unavailable regardless of atlas completion. Recorded knowledge is
retained. Restart on the terminal screen starts another run with that profile, while New Game
remains an explicit profile reset. This clarification does not introduce post-victory travel.

#### Rationale — dlaczego

Zapis po każdej animowanej klatce zwiększyłby koszt pierwszego vertical slice. Najważniejsza obietnica wymaga natomiast, by odkrycie nie zniknęło nawet po zamknięciu gry bezpośrednio po wyborze drogi.

#### Konsekwencje implementacyjne

- Profil i aktywny run są osobnymi, wersjonowanymi DTO.
- Zapis używa stabilnych tekstowych ID, nie referencji Unity ani `InstanceID`.
- Zapis powinien być atomowy i posiadać ostatnią poprawną kopię.

### 6.6. Pauza, ustawienia i powrót do menu głównego

#### Decyzja

Podczas aktywnej planszy na PC i w Editorze klawisz Escape otwiera modalne menu pauzy z akcjami `Resume`, `Settings` i `Exit to Menu`.

- `Resume` oraz ponowne naciśnięcie Escape w głównym widoku pauzy wznawiają dokładnie tę samą planszę.
- `Settings` otwiera tę samą funkcjonalność ustawień dźwięku i muzyki, która jest dostępna w menu głównym. Escape albo `Back` wraca z ustawień najpierw do głównego widoku pauzy, nie bezpośrednio do gry.
- Gdy widoczna jest pauza lub jej ustawienia, wejście rozgrywkowe nie tworzy komend, nie wykonuje AI i nie zmienia tury, pozycji, zdrowia, jedzenia ani stanu narzędzi.
- `Exit to Menu` zachowuje ostatnią zatwierdzoną granicę planszy, odłącza aktywny run od bieżącej sesji i wraca do menu głównego. Nie zapisuje zmian wykonanych w środku planszy. Poprawny zapis pozostaje dostępny dla `Continue`; akcja nie usuwa profilu, ustawień audio ani lokalnego rekordu.
- Trwałe porzucenie runu jest osobną, jednoznaczną akcją. Usuwa bieżący i zapasowy plik runu, ale nigdy plik profilu.
- Przed wznowieniem, wyjściem, wyłączeniem kontrolera albo zmianą sceny gra przywraca normalny upływ czasu i usuwa blokadę wejścia.

Mobilny sposób otwierania pauzy pozostaje poza tym zakresem do rozstrzygnięcia O-004. Relacja `Exit to Menu` z wersjonowanym `Continue` została rozstrzygnięta w O-006: poprawny run save pozostaje dostępny do wznowienia.

#### Rationale — dlaczego

Menu otwierane podczas rozgrywki jest granicą sterowania, a nie kosmetyczną nakładką. Samo zatrzymanie `Time.timeScale` nie blokuje kodu czytającego input w `Update`, więc bez jawnej bramki gracz mógłby tracić zasoby lub wykonywać akcje pod menu. Jedna współdzielona funkcjonalność ustawień zapobiega rozjazdowi wartości i prezentacji pomiędzy scenami, a jawne porzucenie legacy runu chroni kolejny start przed stanem pozostawionym przez obiekty `DontDestroyOnLoad`.

#### Konsekwencje implementacyjne

- Stan widoku pauzy jest przejściowym stanem prezentacji i nie należy do `ProfileState`, `RunState` ani formatu save.
- Kontroler pauzy musi osobno zarządzać widocznością UI, fokusem `EventSystem`, blokadą wejścia oraz odtworzeniem upływu czasu.
- Menu główne i pauza korzystają ze wspólnego panelu lub kontrolera ustawień; nie utrzymują dwóch niezależnych implementacji tych samych przełączników.
- Powrót do menu odłącza run od sesji bez usuwania ani nadpisywania ostatniego checkpointu i jest bezpieczny przy wielokrotnym wywołaniu.
- Test integracyjny musi udowodnić brak kosztu podczas pauzy, poprawne przejścia Escape/Back oraz odtworzenie ostatniej zatwierdzonej granicy po `Exit to Menu` i `Continue`.

## 7. Atlas i świat

### 7.1. Stały świat dla jednego profilu

#### Decyzja

The world macrograph is stable between runs. The first vertical slice uses a hand-authored graph. A local layout belongs to a stable route segment and may be generated again for that segment in another run.

W przyszłości nowy profil może otrzymywać świat wygenerowany raz z szablonów. W takim wariancie pełny wynik generowania grafu musi zostać zapisany; sam seed nie jest wystarczającą gwarancją po zmianach generatora.

#### Rationale — dlaczego

Trwały atlas ma wartość tylko wtedy, gdy notatki odnoszą się do stabilnych miejsc i dróg. Ręczny graf pozwala także świadomie projektować wskazówki, rozwidlenia, powroty oraz tempo ujawniania celu.

#### Konsekwencje implementacyjne

- Węzły i krawędzie mają stabilne tekstowe ID niezależne od kolejności w Inspectorze.
- Zmiana lokalnego seeda nie zmienia położenia cmentarza, sadu ani landmarku.
- The local generator receives the full `BoardAddress`, segment generation configuration, and biome family. A node ID may be contextual metadata but never the board identity by itself.

### 7.2. Kierunek podróży

#### Decyzja

Podróż prowadzi zasadniczo z południa na północ. Graf może zawierać ruch na wschód i zachód, odnogi oraz ponowne połączenia, ale postęp kampanii jest czytelny geograficznie.

#### Rationale — dlaczego

Stały kierunek daje wyprawie cel, wspiera opowieść środowiskową i naturalnie uzasadnia przechodzenie do zimniejszych biomów. Jest czytelniejszy niż abstrakcyjna lista rosnących numerów poziomu.

#### Konsekwencje implementacyjne

- Każdy węzeł posiada pozycję atlasową i warstwę dystansu.
- „Dzień” wynika z postępu wyprawy, a nie z ponownego załadowania sceny.
- Wskazówki używają spójnych kierunków świata.

### 7.3. Stany odkrycia

#### Decyzja

Węzeł używa stanów:

1. `Unknown` — nie jest ujawniony;
2. `Rumored` — istnieje trwała, niepełna wskazówka;
3. `Sighted` — gracz dostrzegł kierunek lub zarys miejsca;
4. `Visited` — gracz dotarł do miejsca i zna jego stabilną tożsamość.

Droga używa co najmniej `Unknown`, `Sighted` i `Traversed`.

#### Rationale — dlaczego

Jeden boolean `discovered` nie odróżnia plotki, obserwacji i osobistego doświadczenia. Stopnie odkrycia pozwalają stopniowo uzupełniać atlas bez zdradzania całej topologii.

#### Konsekwencje implementacyjne

- Samo wyświetlenie osiągalnych kierunków może utrwalić `Sighted`.
- Wybranie i pokonanie drogi utrwala `Traversed`.
- Dotarcie do celu ustawia `Visited` nawet wtedy, gdy gracz później zginie w tym miejscu.
- Nie istnieje status `Cleared` ani obowiązkowy procent kompletności.

### 7.4. Stabilne i dynamiczne informacje

#### Decyzja

Trwale zapisywane są informacje stabilne, np. położenie, typ miejsca, landmark, charakterystyczny teren i stała relacja między drogami. Zwykłe łupy, dokładne rozmieszczenie zombie, pogoda oraz tymczasowe zdarzenia należą do runu lub planszy.

Historical observations are also persistent knowledge without becoming promises about the next run. The atlas may retain what the player actually observed on a route, including a completed-sample range, while the next run's concrete item instances remain dynamic.

#### Rationale — dlaczego

Jeżeli atlas zapisuje losowe łupy tak, jakby zawsze tam były, zaczyna wprowadzać gracza w błąd. Jeżeli wszystko jest dynamiczne, mapa nie dostarcza użytecznej wiedzy. Jasny podział pozwala łączyć rozpoznawalność z niepewnością.

#### Konsekwencje implementacyjne

- UI MUSI wizualnie odróżniać informacje trwałe od warunków aktualnej wyprawy.
- Znana droga nie powinna zawsze być automatycznie najlepsza; jej wartość może zależeć od narzędzi, zasobów i pogody.
- Atlas wording must distinguish an authored rumor, a past observation, and current-run availability.

### 7.5. Wybór drogi

#### Decyzja

At a reached node, the player chooses among at most a few outgoing edges described by observable, diegetic clues. A rumor does not reveal exact loot or percentage risk. Exact numbers may appear only as clearly historical observations from completed travel, never as a guarantee for the next run.

Przykłady:

- dym na północnym zachodzie;
- gęste drzewa;
- ślady przy drodze;
- szum wody;
- świeże tropy zombie.

#### Rationale — dlaczego

Wybór „lewo albo prawo” bez informacji jest losowaniem, nie decyzją. Pełne statystyki usuwają natomiast interpretację i poczucie eksploracji. Wskazówka ma pozwalać na hipotezę, ale nie gwarantować wyniku.

#### Konsekwencje implementacyjne

- Każda krawędź posiada kierunek i dane wskazówki.
- Ekran wyboru pokazuje wyłącznie wiedzę dostępną postaci.
- Wybór jest zapisywany przed przejściem do następnej planszy.
- The route view shows route length separately from aggregated resource knowledge so that a longer edge is not compared to a shorter edge by raw totals alone.

### 7.6. Język wizualny atlasu

#### Decyzja

- trwałe odkrycia: grafit lub tusz;
- przebyte drogi: trwała linia;
- aktualna wyprawa: kolorowe wyróżnienie;
- aktualna pozycja: ruchomy znacznik;
- plotki i niepewne kierunki: linia przerywana lub szkic;
- nieodkryty obszar: bez pełnej topologii.

**Progressive atlas:** Only visited places are positioned on the map. A sighted, untraversed
road is a short dashed direction stub from a visited place, with its clue and route length
available in the inspector. Untraversed roads with non-compass directions or a bearing shared
with another known road from the same place use separate unpositioned notes without inventing
map geometry. A road's destination, coordinates and connection stay hidden even if
the destination was visited by a different road. Completing the final segment reveals the
connection and the reached place; reaching the next route choice reveals its outgoing stubs.
Rumors remain separate from positioned places. Recorded knowledge persists across runs, but
only legal outgoing roads at the current checkpoint are selectable for travel. The reader does
not discover anything. Existing profile discovery states and save formats are unchanged.
Previously recorded supply observations and fixed tool discoveries remain tied to their owner
road; a tool icon on a stub marks the road without implying its exact position on the map.

**Route preview clarification - M7.25 (2026-11-11):** The focused outgoing route option must
be unambiguous without reading its clue name. Use a high-contrast selected background, text,
outline and a non-color selection mark; inactive options must not look preselected. Keyboard
focus and pointer hover identify the same option. Preview frames the stub or note for an
untraversed road or the destination for a traversed road, retaining the current-position
indicator. Bring the framed element into the pannable map viewport without committing travel
or revealing unknown content. An optional slow opacity pulse may emphasize the frame when
atlas animations are enabled;
animation-off retains the same clear static selection, with stable text and control dimensions.
Changing selection, leaving the preview or closing/rebuilding the atlas removes the old cue.

#### Rationale — dlaczego

Gracz musi natychmiast widzieć, co należy do długoterminowego atlasu, a co zniknie po śmierci. Czytelna materialność mapy wzmacnia poczucie jej własnoręcznego uzupełniania.

## 8. Długość wyprawy i struktura milestone'ów

### Decyzja

- Pierwszy test atlasu obejmuje około 5 dni i kończy się placeholderem lub pierwszym landmarkiem.
- Pierwszy pełny vertical slice obejmuje około 10 dni.
- Landmark występuje około dnia 5, finał około dnia 10.
- Kampania 20–25-dniowa jest rozszerzeniem po pozytywnych playtestach.
- Kampania 30–40-dniowa nie jest obecnym zobowiązaniem.

Status: **Hypothesis** dla dokładnej liczby dni, **Accepted** dla ograniczania pierwszego zakresu, **Deferred** dla długiej kampanii.

### Rationale — dlaczego

Największym ryzykiem nie jest brak contentu, lecz to, czy gracze chcą po śmierci rozpocząć następną wyprawę i wykorzystać atlas. Dziesięć dopracowanych dni pozwala sprawdzić pełną pętlę znacznie wcześniej niż długa kampania.

### Konsekwencje implementacyjne

- Kod nie używa warunku `day % 5 == 0` do wybierania specjalnych poziomów; landmark jest typem węzła grafu.
- System musi obsłużyć rozszerzenie grafu bez zmiany semantyki save'ów.
- Pierwsze zwycięstwo POWINNO być możliwe z częścią atlasu nadal nieodkrytą.

## 9. Kontrakt planszy

### Decyzja

Zwykła plansza vertical slice:

- ma domyślnie 8×8 pól gry;
- posiada jawny start i co najmniej jedno wyjście;
- traktuje pola brzegowe jako normalną część przestrzeni;
- oferuje więcej niż jedną sensowną linię ruchu, jeśli pozwala na to archetyp;
- nie wymaga losowo zdobytego narzędzia do obowiązkowego wyjścia;
- may be regenerated on a later run for the same stable route segment;
- jest walidowana przed pokazaniem graczowi.

### Rationale — dlaczego

Obecny generator losuje elementy tylko wewnątrz planszy, pozostawiając wolny obwód i stałe wyjście w rogu. Tworzy to dominującą, mało interesującą trasę. Model-first i walidacja mają zapewnić poprawną, lecz nadal zmienną sytuację taktyczną.

### Konsekwencje implementacyjne

- Generator najpierw tworzy `BoardBlueprint`, potem go waliduje, a dopiero na końcu tworzy widoki.
- Every blueprint carries its full stable `BoardAddress`; node/day metadata alone cannot identify a local board.
- Start, wyjścia i krytyczna droga są rezerwowane przed dekoracją.
- Po ograniczonej liczbie nieudanych prób używany jest ręczny fallback.

### Walidacja

Walidator sprawdza co najmniej:

- granice i unikalność współrzędnych;
- osiągalność wymaganych wyjść;
- brak obowiązkowego losowego narzędzia;
- minimalny dystans zombie od startu;
- zakres długości najkrótszej drogi;
- brak gwarantowanej bezpiecznej autostrady na obwodzie.

## 10. Kontrakt tury

### 10.1. Koszt akcji

#### Decyzja

- Każda zaakceptowana komenda planszowa kosztuje dokładnie jedną turę i bazowy koszt jedzenia.
- Odrzucona komenda nie zużywa tury, jedzenia ani narzędzia.
- `WaitCommand` jest zaakceptowaną akcją i kosztuje turę.
- Jedzenie na polu docelowym jest podnoszone automatycznie przy wejściu; narzędzia wymagają świadomej `InteractCommand`.
- Otwieranie mapy, wybór slotu, podgląd celu i anulowanie UI nie kosztują tury.
- Zwykły ruch w nieinteraktywną przeszkodę jest odrzucony.
- Próba wejścia w obiekt z jednoznaczną interakcją kontekstową może zostać znormalizowana do zaakceptowanej komendy interakcji, jeżeli UI wcześniej to sygnalizuje.

#### Rationale — dlaczego

Koszt musi zależeć od zaakceptowanej decyzji, nie od przypadkowego inputu, klatki ani liczby wywołań metod. W przeciwnym razie gracz nie może wiarygodnie planować głodu i faz zombie.

#### Konsekwencje implementacyjne

| Czynność | Tura | Jedzenie | Faza zombie |
| --- | --- | --- | --- |
| poprawny ruch | tak | tak | tak |
| `Wait` | tak | tak | tak |
| zaakceptowana interakcja/pchnięcie/kopanie | tak | tak | tak |
| poprawne użycie narzędzia | tak | tak | tak |
| komenda odrzucona | nie | nie | nie |
| wybór aktywnego slotu | nie | nie | nie |
| podgląd mapy lub celu | nie | nie | nie |
| wybór drogi między planszami | nie jest turą planszową | nie | nie |

The automatic-food and fixed-cost rows above remain the active transitional contract through the no-backpack vertical slice. `M9` deliberately supersedes only those item/resource details with the accepted rules in section 27; completed cards such as `M3.4` remain historically correct.

### 10.2. Kolejność faz

#### Decyzja

Jedna tura przebiega w tej kolejności:

1. walidacja komendy;
2. bezpośredni efekt działania gracza, w tym zdobyta nagroda;
3. bazowy koszt zaakceptowanego działania i pozostałe skutki natychmiastowe;
4. sprawdzenie śmierci albo ukończenia planszy;
5. wykonanie wcześniej pokazanych intentów;
6. efekty środowiskowe;
7. ponowne sprawdzenie stanu końcowego;
8. obliczenie i pokazanie intentów następnej tury;
9. odblokowanie wejścia.

W obrębie faz 1-4 ruch gracza ma dokładną kolejność:

1. `ValidateMove`;
2. `MovePlayer`;
3. `CollectAutomaticFood`;
4. `ApplyFoodReward`;
5. `ApplyActionCost`;
6. `EmitStarvationIfFoodIsZero`;
7. `EmitExitIfPresent`, wyłącznie jeżeli gracz przeżył.

Nagroda z automatycznie zebranego jedzenia jest rozliczana przed kosztem tej akcji, więc może uratować gracza przed głodem. Po naliczeniu kosztu najpierw sprawdzana jest śmierć z głodu, a dopiero potem osiągnięcie wyjścia. Jeżeli Food spadnie do zera, akcja kończy się śmiercią i nie emituje ukończenia planszy, nawet gdy gracz wszedł na pole wyjścia. Dotarcie do wyjścia przez żywego gracza kończy planszę przed fazą zombie.

#### Rationale — dlaczego

Jawna kolejność usuwa spory o to, czy zombie może uderzyć gracza już po ucieczce, czy głód zabija przed atakiem oraz kiedy zmiana bramy blokuje zaplanowany ruch. Jest też niezbędna do deterministycznych testów.

#### Konsekwencje implementacyjne

- `TurnResolver` wylicza cały wynik przed animacją.
- Prezentacja odtwarza `GameEvent[]`; nie liczy zasad ponownie.
- Nie można rozpocząć dwóch resolverów jednocześnie.
- Future composite commands must still produce one atomic `TurnResult`; a modal draft is never a partially resolved turn.

## 11. Zombie i intenty

### 11.1. Wspólny kontrakt przeciwników

#### Decyzja

Każdy przeciwnik posiada:

- stabilne `EntityId`;
- czysty stan;
- jedną prostą, nazwaną regułę zachowania;
- planowany `EnemyIntent`;
- widok nieposiadający logiki AI.

Intent jest obliczany i pokazywany przed wejściem gracza, a następnie blokowany do fazy zombie.

#### Rationale — dlaczego

Przewidywalny przeciwnik może być częścią zagadki. Przeciwnik, który po ruchu gracza wybiera potajemnie nową najlepszą odpowiedź, zamienia planowanie w zgadywanie.

#### Konsekwencje implementacyjne

- Planowanie i wykonanie korzystają z tego samego modelu planszy.
- A locked intent never selects a new direction, destination, or target during execution. An invalidated action normally resolves as `Wait`; the Shambler's explicit same-cell movement-to-attack condition and missed attacks follow section 11.3.1 instead of replanning.
- Rejestracja prefabów i kolejność w hierarchii nie mogą wpływać na inicjatywę.

### 11.2. Konflikty intentów

#### Decyzja

W MVP:

- inicjatywa wynika ze stabilnego `EntityId` lub jawnego parametru;
- pierwszy przeciwnik rezerwuje wolne pole;
- kolejny próbujący wejść na to samo pole czeka;
- zamiana miejsc jest zabroniona;
- An invalidated intent does not replan. Ordinary movement conflicts produce `Wait`; a player occupying a Shambler's locked destination uses the declared condition in section 11.3.1. Another enemy occupying that cell is a blocker, not an attack target.

#### Rationale — dlaczego

Reguły konfliktu są częścią zachowania widocznego dla gracza. Pozostawienie ich kolejności komponentów Unity powodowałoby niestabilne i trudne do odtworzenia rezultaty.

#### Accepted sequential occupancy - owner decision 2026-10-09

**Status:** `Accepted`. Movement uses live sequential occupancy, not a phase-start occupancy snapshot.

- Every board character has a deterministic place in its action order. The player-first phase order in section 10.2 remains unchanged; within the current enemy phase, ascending stable `EntityId` determines initiative. Input collection order, hierarchy order, and animation timing cannot change it.
- Locked enemy intents execute one at a time. Each movement checks the authoritative board after all earlier actions in that phase. A later actor may enter a cell that an earlier actor has already vacated, provided the recorded destination remains otherwise legal and empty.
- A destination still occupied by another enemy when an actor executes blocks that movement as `Wait`. The Shambler's declared attack-on-original-player-entry condition remains governed by section 11.3.1; it is not replaced with `Wait`. A blocked actor is not retried after a later actor moves. There is no simultaneous exchange, automatic chain propagation, extra opportunity, or replanning.
- Reciprocal moves remain blocked: neither actor can vacate its source by entering the other's occupied source. A blocked leading actor does not permit followers to overlap it.
- This occupancy decision does not change the accepted Shambler planner's rule against planning through occupied enemy cells. Following behavior for future archetypes can use this execution policy but requires its own planning contract; it is not implemented by this decision.

For the following examples, A starts at `(1,1)` and targets `(2,1)`; B starts at `(2,1)` and targets `(3,1)`. The extended chain adds C at `(3,1)` targeting `(4,1)`. Every listed actor retains one explicit `Move`, and the leading destination is initially free unless marked blocked.

| Chain | Initiative order | Expected final cells | Ordered outcomes |
| --- | --- | --- | --- |
| A -> B -> free | B, A | A `(2,1)`, B `(3,1)` | B moves, A moves |
| A -> B -> free | A, B | A `(1,1)`, B `(3,1)` | A waits, B moves |
| A -> B -> blocked | B, A or A, B | A `(1,1)`, B `(2,1)` | Both wait in initiative order |
| A -> B -> C -> free | C, B, A | A `(2,1)`, B `(3,1)`, C `(4,1)` | C moves, B moves, A moves |
| A -> B -> C -> free | A, B, C | A `(1,1)`, B `(2,1)`, C `(4,1)` | A waits, B waits, C moves |
| A -> B -> C -> blocked | C, B, A or A, B, C | A `(1,1)`, B `(2,1)`, C `(3,1)` | All wait in initiative order |

Each executed actor consumes its retained opportunity once, including a blocked move. No initiative or occupancy state is saved by this policy.

### 11.3. Archetypy vertical slice

#### Decyzja

Vertical slice zawiera co najmniej:

1. **Shambler** — prosty pościg z jawnym rytmem ruchu;
2. **Listener** — reaguje na ostatni słyszany hałas i pokazuje `Investigate`.

Trzeci archetyp, np. biegacz poruszający się po prostej, jest opcjonalny po sprawdzeniu czytelności pierwszych dwóch.

#### Rationale — dlaczego

Shambler uczy pozycji i tempa, Listener tworzy możliwość świadomego manipulowania. Dwa jakościowo różne zachowania są cenniejsze niż wiele wariantów obrażeń.

### 11.3.1. Accepted Shambler rule

#### Owner decision - 2026-10-07

**Status:** `Accepted`. These decisions define M3.7 behavior; they do not accept its implementation or the pending M3.6.3 manual PC smoke.

**Named rule:** Shortest-path pursuit with alternating rest.

- The Shambler knows the player's current cell across the whole local board. There is no detection radius, line-of-sight requirement, hidden aggro, or gameplay RNG.
- In an active phase, it plans `Attack` when the player occupies an orthogonally adjacent, legally reachable cell. Otherwise it plans one orthogonal `Move` on a shortest legal grid path to the player, using BFS or an equivalent deterministic shortest-path method. No diagonal movement or attack is allowed.
- Pathfinding respects bounds, walkable terrain, impassable obstacles, and other actors. The player's occupied cell is the terminal pursuit target, not a cell the enemy may enter. If no legal route exists, it plans `Wait`.
- Equally short legal first steps use the fixed priority **North -> East -> West -> South**. A tie does not itself cause waiting. A future less capable or indecisive archetype requires a separate decision; it is not part of this rule.

#### Cadence and initial planning

- Every Shambler starts a fresh board in the active phase. Its first intent is planned before the first player command; all current Shambler variants share this initial phase.
- The cycle is **active -> rest -> active -> rest**. An active phase allows one move or attack; a rest phase always plans `Wait`, including when the player is adjacent.
- Each executed enemy phase advances the cycle exactly once, including a blocked move, no available route, a missed attack, a conditional attack, or planned rest. An unsuccessful active opportunity is therefore followed by rest, not an immediate retry.
- Planning and presentation do not advance cadence. Rejected player commands, pause, and terminal outcomes reached before the enemy phase do not execute that phase or advance its state.
- Turn order remains player action -> locked enemy phase -> remaining controller phases. For successive accepted nonterminal commands, the enemy outcomes are action, rest, action, rest; there is no additional player turn or resource cost.

#### Locked destinations and attack results

- A planned `Move` retains one fixed orthogonally adjacent destination and the explicit **attack if the player enters this destination** condition. The condition is part of the locked rule, not a fresh planner call or a search for a nearby target.
- At execution, if that destination is still legal and empty, the enemy moves there. If the player now occupies that same legal destination, the enemy stays in its original cell and attacks the player there once. An impassable destination or a different actor blocking it produces `Wait`; it does not cause friendly fire, retargeting, or another movement choice.
- Merely moving next to the enemy on a different cell does not activate the condition. A locked `Wait` never becomes an attack. A stale or missing source actor cannot move or deal damage.
- A planned `Attack` retains the original player identity and target cell. It attacks only that recorded cell: if the original player is no longer there, the attack misses and deals zero damage. It does not follow the player to another adjacent cell, attack a replacement occupant, or become pursuit movement. A no-longer-legal attack is blocked without damage or replanning.
- Attack-result events distinguish a hit from an empty-cell miss and report the recorded cell and actual health change. A miss must remain reproducible as a swing at the announced cell; it is not another attack opportunity. Health and terminal handling retain their existing domain/controller ownership.
- The two current variants retain deterministic damage **10 HP** (`Enemy1`) and **20 HP** (`Enemy2`) as definition data, with the same pursuit rule and cadence. Preserving these values does not make either variant a Listener or introduce new enemy combat statistics.

#### Intent visibility and validation

The player must see the movement destination **and its attack-on-player-entry condition before committing a command**. The M3.9 representation must distinguish this conditional movement from unconditional movement and from a planned attack without relying only on color. Showing only a harmless movement arrow and silently changing it into an attack is not acceptable.

Focused tests must cover shortest paths around obstacles, the North/East/West/South tie-break, initial active phase, a complete cadence cycle including failed opportunities, fixed-cell attack misses, player-on-destination attacks, non-player blockers, and no attacks during rest. The same-cell conditional outcome consumes one existing active opportunity and is followed by rest; it never adds a second action, turn, or cost.

### 11.3.2. Accepted Listener rule - M4.8

**Status:** `Accepted` on 2026-10-15 for the noise-only prototype archetype.

**Named rule:** Investigate the latest audible emission; otherwise wait.

- `BoardState` registers each Listener before initial planning and captures hearing at emission,
	using the exact immutable `NoiseEvent.Noise` footprint displayed by UI. A later move into an
	old footprint does not retroactively hear it; moving outside a heard footprint does not forget it.
- The greatest board-local emission ID wins among heard events, regardless of strength or source
	identity. IDs strictly order even multiple emissions in one player phase. Unheard noise does not
	replace memory. An expired latest signal is forgotten without reviving an older active signal.
- Memory lasts only while that noise is active. Its target is the recorded emission cell, not the
	source actor's new position. Removing the source does not change a still-active noise. New boards
	start without hearing memory; clones retain independent collections and the same immutable values.
- Planning reads that memory without changing it. It retains one orthogonal shortest-path step as
	`Investigate`, with the fixed origin, next cell, noise source cell and emission ID. Equal shortest
	routes use **North -> East -> West -> South**. Bounds, terrain, impassable obstacles and actors
	constrain paths. An occupied source can be approached, but is never entered or attacked.
- No signal, arrival at its source, an invalid actor or an unavailable path produces target-free
	`Wait`. This first Listener has no hidden player pursuit, sight cone, random perception, attack
	conversion or Shambler active/rest cadence. Each executed enemy phase consumes one opportunity.
- Execution uses the announcement already shown before the player command. A new signal changes
	the next plan only. Expiration of the original noise, a changed origin or an illegal/occupied
	destination blocks the recorded step as `Wait`; there is no alternate route, retry or replanning
	within that opportunity. Rejected commands and early terminal outcomes do not consume it.
- Shambler and Listener opportunities share ascending stable actor-ID initiative and live sequential
	occupancy. UI distinguishes the immediate investigation step (magnifier) from the heard source
	(linked diamond), without calculating another path or changing domain state.
- Explicit authored `Listener` content maps to `enemy.listener`; the two Shambler damage variants
	remain Shamblers. Published versioned generation configurations and saved initial layouts are
	unchanged by M4.8. The moderated M4.9 fixture owns the human readability assessment.

## 12. Hałas

**Accepted owner correction (2026-11-06):** Movement noise has strength 2 and is active only
in the emitting turn. It expires before the next accepted command's enemy phase and planning;
rejected input does not age it. Each later step emits its own new signal. Interaction/tool
lifetimes are unchanged (prototype interaction strength 4, lifetime 2). This domain lifetime
is independent of authored footstep audio duration.

### Decyzja

Hałas jest jawnym zdarzeniem rozgrywki posiadającym źródło, pozycję, siłę/zasięg i czas obowiązywania. Nie jest wyłącznie odtwarzanym klipem audio.

### Rationale — dlaczego

Hałas łączy ruch, narzędzia, przeciwników i puzzle w jeden system. Daje graczowi możliwość przyjęcia krótkoterminowego ryzyka w zamian za szybszą drogę albo celowe zwabienie zombie.

### Konsekwencje implementacyjne

- Akcje deklarują hałas w wyniku resolvera.
- Listener używa dokładnie tego zdarzenia, które sygnalizuje UI.
- Nie ma ukrytego losowego testu „czy zombie usłyszało”.
- Siła hałasu jest konfigurowalna i czytelnie komunikowana.

### 12.1. Stone-lure prototype - owner decisions

**Status:** `Accepted` on 2026-11-30 for the controlled M5.8-M5.11 prototype.

**Owner amendment (2026-12-02):** Stone impact lifetime is `4`, replacing the initial `2`.
Only the stone signal changes; movement/interaction noise and enemy cadence remain unchanged.
Aiming distinguishes orange legal landing outlines from menu-blue hearing outlines (`#32A4A4`);
the selected cursor remains white when legal and gray when forbidden.

**Owner prototype verdict (2026-12-02):** `Accept` after the corrected owner playtest confirmed
deliberate diversion/passage and storage into new/existing piles, with an explanation of the
isolated inaudible landing. The initial incorrect prediction and later hints remain part of
the evidence, not blind success. This verdict closes M5.11 only; normal-run supply and production
integration still require a separately approved policy and implementation scope.

**Owner normal-game supply decision (2026-12-02), M5.12:** Stones are ordinary ground items,
placed on generated boards through the same item-placement and explicit pickup flow as food.
They are not pushable boulders, food rewards, tool charges or an automatic starting allowance.
Use the existing `Use now` / `Store` / `Leave`, one-stone throw and stone-only stack rules.
Keep the existing food/medical supply bands; stone placement must not replace guaranteed food.
Carried quantities still survive ordinary transitions and Continue without refills. New supply
uses a new generation version; saved older board identities retain their published placement.
The following prototype-only distribution restriction records the M5.8-M5.11 boundary;
this explicit M5.12 decision now authorizes ordinary ground supply, not a new loot subsystem.
M5.12 implementation (2026-12-03) publishes `ordinary.board.v1/7` for new ordinary route
segments. Its separate `stones` budget is `0..2` initially observable single-stone pickups per
board, including the opening; food and medical bands/rewards are not reduced. Retry/fallback
outputs obey the same requested bands. The ground view is a small nonblocking pebble, not a
pushable boulder. Saved ordinary versions `1..6`, the historical single-board opening and
imported legacy RNG retain their address, seed and placement algorithm. Committed carried
stock is restored as saved, never topped up. Run schema `9` and profile schema `2` are unchanged.

- A stone lands on an empty walkable cell other than the player's cell, at Manhattan distance
	at most `3`. Intermediate obstacles do not block the throw. Occupied, obstructed, missing,
	nonwalkable and out-of-bounds landing cells reject without cost.
- The landing emits one noise with strength `4` and lifetime `4`, using the existing noise
	propagation and accepted-command aging rules: creation does not age the new noise; each
	subsequent accepted command ages it once before the enemy phase. Rejection ages nothing.
	There is no additional throw-origin emission, damage or stun.
	A Listener executes its already locked action before a new signal affects its next plan;
	later audible noise replaces its memory under section 11.3.2. Shamblers remain unchanged.
- Stones are carried items, not tools or a new run-level counter. A stone pile occupies `1x1`
	main-grid cells and holds `1..5` stones. Each side pocket may also hold one pile of up to `5`.
	This is an owner-approved stone-only exception
	to section 27.4's no-stack baseline, not permission for general item stacking.
- Pocket use throws one stone before one otherwise ordinary non-inventory primary command,
	under section 27.8's atomic one-item/one-cost/one-enemy-phase budget. A throw alone pairs with
	`Wait`. Landing legality and range use the player's pre-primary position. A later movement
	or interaction emission in that same accepted result may supersede the lure for listeners
	that hear it. An invalid primary or landing rejects the entire proposal without consumption.
- In `B`, throwing is one ordered `Use` action under section 27.7. Up to two throws, including
	two units from one pile, may share that paid session. Both targets are selected in the draft
	before `Finish`; all effects and the final layout are validated before any mutation. Each
	accepted throw emits in action order; the last audible emission wins. Other item actions
	retain the same two-action total. A stone is never silently converted into health or satiety.
- Stones on the ground use `Use now` / `Store` / `Leave`. `Use now` selects a legal landing from
	the post-primary player cell and throws one unit after the entry/reveal effect but before
	the single action cost and enemy phase. A remainder stays on that ground identity. Invalid
	aiming and cancellation are free. The normal entry-only reoffer rule remains unchanged.
- `Store` into an explicitly selected existing stone pile transfers as many units as fit up
	to `5`; excess stays on the same ground identity. An empty valid anchor receives the pile
	under the existing transfer contract. Full piles, unavailable anchors and stale quantities
	reject without loss or a fallback placement. No automatic global packing or merging occurs.
- Merging and splitting stone piles are reorganization within one paid bag session, not extra
	item actions. They preserve the total quantity after its ordered uses/discards. A merge
	keeps the chosen destination identity and removes an emptied source; a split creates a fresh
	stable run-local identity only on accepted commit. Preview allocates no authoritative IDs.
	`Discard` destroys the entire selected pile. Quantity zero is represented by removing the
	item, never by an owned empty pile. Non-stone items retain quantity `1` and their old behavior.
- Item quantities and any split-identity allocation state are run-owned and versioned with
	the run save. Migrate every older carried item to quantity `1` without granting stones or
	changing its identity, resources, travel, RNG or profile. Reject malformed quantities,
	non-stone stacks and incompatible content; exercise isolated backup/recovery behavior.
	Preview and rejected commands mutate neither quantities, allocation state nor revision.
- Ordinary board/route transitions preserve committed piles without refills. Continue restores
	the existing stable checkpoint, including its exact quantities, without a separate grant;
	unsaved local turns retain the existing checkpoint rollback semantics. Death/victory/new run
	discard old inventory without erasing profile knowledge. No exact-turn resume is introduced.
- The controlled puzzle starts with `3` stones: one in each pocket and one in the main grid.
	Explicit test-ground piles exercise collection and stacking. Throwing consumes a unit and
	never creates a recoverable landing item. No automatic refill, normal-run starting supply,
	production drop, generator change or mandatory stone-dependent exit is authorized.
- M5.11 uses one actual playtest with the owner as explicitly limited prototype evidence.
	Before revealing outcomes, the participant predicts locked-action versus next-plan timing
	and chooses an audible landing; then deliberately passes the Listener and explains an
	inaudible or overwritten lure. Record actual attempts, quantities, costs and explanations,
	followed by a dated owner `Accept`, `Revise` or `Defer`. This is not a cohort success-rate
	estimate, and automated tests cannot provide the human observations or verdict.

The accepted timing examples assume the Listener starts with a locked `Wait`, unless noted.
All accepted rows pay one centrally sampled cost (`1` or `2` satiety), never a per-stone cost.

| Proposal | Quantity and immediate effects | Locked opportunity | Next plan |
| --- | --- | --- | --- |
| Pocket throw + `Wait`, audible landing | Spend one; one strength-4/lifetime-4 landing emission | Executes the already shown `Wait` | Investigates that landing if still active and reachable |
| Audible throw with an existing locked investigation | Spend one; new landing memory replaces the old signal | Executes the original recorded step, or blocks under its original rule | Uses the new landing; no execution-time retargeting |
| Inaudible throw + `Wait` | Spend one; old unexpired hearing memory remains | Original opportunity only | Old memory, or `Wait` if none |
| Pocket throw + later audible step | Spend one; impact, then normal movement noise | Original opportunity only | The later heard step wins; an unheard step does not replace the impact |
| Two bag throws in one `Finish` | Spend two; emit in action order; one bag turn | One original opportunity, not two | Latest audible impact wins |
| Out-of-range/blocked/stale/depleted throw or invalid primary | Spend zero; no effect, emission, aging, revision or cost | Not executed | Unchanged |
| Latest heard signal expires | No older signal is resurrected | A recorded investigation may explicitly block | `Wait` unless a newer active signal was heard |
| Shambler near an audible impact | Throw still spends one normally | Its original pursuit/rest/attack rule | Ordinary Shambler planning, never stone attraction |

## 13. Narzędzia

### 13.1. Ogólna rola

#### Decyzja

Gracz ma dwa sloty narzędzi. Narzędzia są częścią `RunState`, mają ograniczone użycia i zapewniają szybsze lub taktycznie odmienne rozwiązania. Nie są losowymi kluczami do obowiązkowych drzwi.

**Owner amendment (2026-11-24):** Tool lifetime is definition-specific. The acquired axe has no
use or durability limit for the current run, as specified in section 13.2; this supersedes the
limited-use assumption above and its rationale for the axe only. Unlimited shovel use has not
been approved by this amendment.

All tools and carried items belong to the run, never to permanent profile equipment. Death or
any other terminal end of the run, including victory, discards all equipped tools and all
contents of the future backpack and side pockets. A new run inherits none of that equipment or
inventory; any starting equipment must come from its explicit starting configuration. Ordinary
board/segment/route transitions and Continue of the same run do not trigger this reset. Profile
knowledge, atlas records and discovered facts retain their separate persistence rules.

#### Rationale — dlaczego

Dwa sloty wymuszają wybór bez tworzenia rozbudowanego inventory managementu. Ograniczone użycia tworzą koszt okazji. Alternatywa bez narzędzia chroni run przed softlockiem wynikającym z losowego dropu.

The two slots remain a separate equipment bar after M9. They are not cells in the spatial bag, and side pockets are not tool slots.

#### Konsekwencje implementacyjne

- `ToolDefinition` zawiera niezmienne dane; stan konkretnej instancji znajduje się w runie.
- Niepoprawny cel nie zużywa tury ani ładunku.
- Zamiana narzędzia jest świadomą, modalną decyzją.
- W vertical slice nie ma craftingu, drzewka ulepszeń ani rozbudowanych napraw.
- A conscious tool pickup routes the tool instance to a free generic tool slot; with both slots occupied, the player chooses `Replace` or `Leave` and nothing is destroyed silently.
- In the M5.6 equipment flow, confirmed `Replace` exchanges the selected equipped tool with the concrete ground tool. The displaced tool remains at the same ground entity/cell with its original instance ID and charges; it does not inherit the picked-up tool's authored source ID. This is not a generic carried-item discard or drop command. `Leave`, cancellation and stale decisions preserve the existing ground instance and equipment for free. Pickup never spends or refills a tool charge.

### 13.2. Siekiera

#### Decyzja

Siekiera pozwala pokonać krzew lub miękką drewnianą przeszkodę znacznie szybciej niż rękami, ale generuje duży hałas. Drugie zastosowanie, po walidacji pierwszego, może polegać na stworzeniu blokady z oznaczonego drzewa.

**Accepted lifetime (2026-11-24):** An acquired axe remains usable without charge spending,
depletion or wear during the current run. Its accepted actions still cost a turn and the
current action's Food/satiety cost and emit the existing noise; rejected actions remain free.
Acquisition does not create a permanent profile unlock or guarantee an equipped slot: conscious
tool replacement retains the existing exchange behavior. Death or another terminal run end
discards the axe with the rest of the run inventory.

**Compatibility decision (2026-11-24):** The owner explicitly approved applying unlimited axe
use to existing saves, including axes whose stored charges are zero. Preserve their instance
IDs, stored charge snapshots and all other run data; do not refill or reset the save. Run schema
6 and its historical readers remain unchanged. The definition's reusable policy, not a rewrite
of its stored instance, determines whether an action requires or spends a charge. The existing
positive `maximumCharges` value remains a compatibility snapshot, not an axe-use limit.

**Implementation status (2026-11-24):** Source changes now mark `axe.basic` reusable, bypass
depletion and charge spending for its actions, and omit its counter from equipment, ground-tool
and picker presentation. Finite-use tools retain their charge policy. Domain, runtime, solver
and test assemblies first compiled through .NET while Unity was prohibited. The owner later
lifted that restriction on 2026-11-24. Fresh Unity verification passed 321 EditMode and 69
graphics-enabled PlayMode cases without failures or skips, including retained saves, finite-use
tools, rendered labels, travel/Continue and terminal-run restart. Independent Reviewer PASS
found no material issues; the axe lifetime correction is Done. The resource panel remains
Planned. No player-save reset or shovel policy change is authorized.

#### Rationale — dlaczego

Samo „szybciej” jest mało interesujące. Hałas zamienia oszczędność czasu w ryzyko przestrzenne i wiąże narzędzie z zachowaniem Listenerów.

### 13.3. Łopata

#### Decyzja

Łopata pozwala szybko wykopać oznaczony schowek. Drugim zastosowaniem może być dół tymczasowo zatrzymujący zombie.

#### Rationale — dlaczego

Łopata łączy eksplorację i manipulowanie planszą. Dzięki temu nie jest wyłącznie animacją szybszego zbierania jedzenia.

### 13.4. Wiedza o narzędziach

#### Decyzja

Pierwsze zaobserwowanie konsekwencji może odkryć fakt, np. `AXE_CREATES_LOUD_NOISE` lub `PIT_TRAPS_SHAMBLER`.

#### Accepted Profile Knowledge Contract - M5.7, M7.23

Mechanical knowledge belongs to the profile, not the reader or the current run. Only ordered
presentation of an actual consequence emits a supported `FactObservation`: axe noise after its
footprint is shown, a Shambler after actual pit entry is shown, or a Listener's executed
investigation after its movement is shown. Planning, preview, cancellation, rejection, pit
creation alone and unpresented resolver output do not discover facts. Each stable fact ID creates
one `FactDiscovery`; gameplay rules never require this knowledge to work.

The profile checkpoint precedes discovery feedback. Failed writes retain pending discoveries for
retry without a second discovery event. Existing profile schema v2 IDs remain authoritative and
already known facts do not replay discovery feedback on load. Death and a new run preserve knowledge;
only explicit New Game replaces the profile. Missing definitions use a neutral placeholder and
retain their saved IDs.

The shared atlas reads only recorded entries with working English text and distinct icons. It contains
no unknown checklist, hidden rule identifiers, source-location hints, completion percentage,
tutorial or stat bonus. Its own input block makes reading free without releasing pause or other
modal ownership. The standalone Field Notes screen is removed by the owner's 2026-11-09 decision.
The atlas is both the route-choice view and the free reader during a board or after a terminal outcome. Every
known node and road is mouse/keyboard selectable; inspection fills the information panel without
discovering topology, saving, spending resources or choosing travel. Only explicit legal outgoing
route confirmation travels. Recorded observations are accessible in that same information panel.
Unknown nodes, edges and facts never create selectable controls or hidden-definition text.
During voluntary reading, terminal Restart/Menu controls relinquish focus and cannot receive
pointer input over the reader. Closing restores their ownership and any already visible final
atlas rather than hiding the retained map or starting another run.

Discovery feedback belongs to the current board, not the profile's UI lifetime: acknowledgement
or leaving the board clears its transient queue. This never erases the saved fact or replays its
discovery event. Resource statistics are still deferred to M8.4; an unrecorded value is not zero,
an average, a future loot guarantee or an inferred observation.

Mechanical `FactDiscovery` is not M8.5 `ToolSourceSighted`; source-system labels
describe provenance, not atlas locations. The authored registry and exact observation/text mapping
are documented in [Testing](Testing.md#m57-field-notes).

#### Rationale — dlaczego

Dziennik powinien utrwalać doświadczenie, a nie zastępować eksperymentowanie tutorialowym tekstem.

## 14. Landmarki i zagadki

### Decyzja

Landmark korzysta z tych samych komend, siatki, narzędzi, zombie i resolvera co zwykła plansza. Pierwszy landmark używa pchanych głazów, płyt i bram oraz oferuje co najmniej dwa sensowne rozwiązania albo rezultaty.

Nie jest osobną minigrą. Nie jest w pełni proceduralnym Sokobanem.

### Rationale — dlaczego

Zagadka systemowa wzmacnia wiedzę przydatną także poza poziomem specjalnym. Osobna minigra uczy reguł, które zaraz zostają porzucone. W pełni proceduralne układanki są kosztowne w projektowaniu, automatycznej weryfikacji i QA.

### Konsekwencje implementacyjne

- Głazy, płyty i bramy są stanem domenowym oraz generują zdarzenia.
- Landmark jest konkretnym typem węzła grafu, nie sprawdzeniem modulo dnia.
- Obowiązkowe rozwiązanie nie wymaga losowego narzędzia, chyba że narzędzie jest zagwarantowane przed wejściem.
- Musi istnieć rozwiązanie awaryjne albo pewność rozwiązywalności.
- Warianty są ręcznie przygotowane i automatycznie sprawdzane solverem lub enumeracją stanów.

### Walidacja

- zero znanych softlocków;
- co najmniej dwa sensowne rezultaty;
- gracz potrafi opisać koszt swojego rozwiązania;
- podstawowe warianty przechodzą automatyczny test rozwiązywalności.

### 14.1. Plate And Gate Rules

Authored plates and gates are fixed, non-exit terrain with explicit stable textual link IDs.
Each plate declares `Actors`, `Boulders`, or `ActorsOrBoulders` pressure. Actors include the
player and enemies; only an explicitly authored blocking interactive `landmark.boulder`
counts as a boulder. Items and unrelated obstacles never press a plate.

Each gate declares `All` or `Any` over every plate with exactly the same link ID. At least
one plate and one gate are required per link. Several gates may share a link and explicitly
use different combination rules. Labels expose the connection and rule; there is no hidden
dependency, latch, timer or extra command to activate it.

`BoardState` derives pressure and gate walkability immediately after every successful
occupancy mutation. An atomic push recomputes once after both player and boulder move,
without an intermediate pressure flicker. Closure blocks new entry immediately, but never
crushes, damages, removes or displaces an existing occupant. An actor may leave a closed
gate; boulder pushes still require both traversed terrain cells to be walkable under M6.2.

Changed-plate events precede changed-gate events, immediately after the causal movement or
interaction and before its remaining cost/noise/terminal handling or the next enemy's
opportunity. Closed-gate destinations invalidate retained enemy steps as `Wait`, without
retargeting or replanning. Environment changes are recorded before subsequent terminal
checks/planning. Initial composition derives state without a gameplay event, cost or RNG.

Presentation replays immutable transition snapshots in order, not the later final board
state. Setup and cancellation recovery synchronize from current domain state; animation
never decides passability or refunds an accepted action. Link/content validation rejects
incomplete authoring before publication; it is not a dynamic puzzle-solvability proof.
Plate/gate state is board-local and adds no save fields or mid-board persistence.

## 15. Biomy, pogoda i narracja podróży

### Decyzja

Pierwszy vertical slice posiada dwa biomy różniące się regułą, nie tylko grafiką. Kierunek północny prowadzi do chłodniejszego środowiska. Pogoda może zmieniać warunki bieżącego runu. Pełne pory roku nie należą do MVP.

**Accepted (2026-12-10):** An accepted player step onto snow increases its movement-noise propagation budget by one (normally 2 to 3). The destination determines the bonus. Sound follows the existing walkable propagation paths; walls, lifetime, turn cost, Satiety cost, and other noise sources are unchanged. Forest uses the ordinary footstep budget on non-snow terrain. A painted Snow tile and ordinary floor covered by a Cold zone road use the same rule; other explicit floor types and legacy landmark layouts are not converted.

**Accepted (2026-12-26):** Each accepted step onto a painted Desert tile costs twice the normal pre-command Satiety cost, including steps that resolve a ground pickup. Waiting and other stationary actions keep their normal cost. A shovel cannot unearth a cache or dig a pit on a painted Asphalt tile. A blocked attempt spends no turn, Satiety, or charge; hand excavation remains unchanged. Other proposed rules remain hypotheses; seasons are deferred.

### Rationale — dlaczego

Ochładzanie świata wizualizuje geograficzny postęp i pozwala dawkować reguły. Pory roku wprowadziłyby osobną oś czasu, która może być mylona z podróżą na północ oraz wymagałaby znacznie większej ilości contentu.

### Konsekwencje implementacyjne

- `BiomeDefinition` określa dostępne tereny, rodziny generatora i modyfikatory reguł.
- Biom nie może być wyłącznie zestawem sprite'ów.
- Pogoda jest dynamicznym stanem runu, a nie trwałą notatką atlasu, chyba że chodzi o cechę klimatu miejsca.

### Biome, Route And Segment Hierarchy - Accepted 2026-11-16

A biome is the shared definition of visual presentation, available terrain/content types and
the accepted biome rules. Several distinct named routes may belong to one biome. Each route
has a stable textual ID independent of its display name and owns its ordered stable segments;
it references the biome rather than duplicating its palette and rules in every board.

An authored board is assigned to a specific segment, not to a biome-wide or route-wide random
pool. A route can therefore mix normally generated segments with individually authored ones,
including a special situation in the middle of the journey. A special segment is not
automatically a landmark, a new world node, a new mechanic or an extra day.

Each segment resolves content and presentation against its route's biome and its own exact
generation configuration. Do not infer the biome from the destination node or a route name.
Cross-biome routes require separately specified transition rules; they are not introduced by
the initial assignment tool. This hierarchy does not remove the accepted requirement for
mechanically distinct slice biomes; the accepted terrain rules are specified above. The current
prototype catalog remains supported until M8.2 supplies explicit biome definitions. No new
biome assets, terrain mechanics or campaign content are implemented by this documentation change.

The accepted 2026-11-22 segment-pool amendment in section 27.2 extends a segment's authored
content source to a finite pool. It does not introduce route-wide or biome-wide pools or change
this hierarchy.

## 16. Losowość, deterministyczność i generator

### Decyzja

Losowość wybiera sytuację przed decyzją gracza, ale nie ukryty wynik zaakceptowanej akcji. Generator jest deterministyczny dla znanego wejścia i używa własnych strumieni RNG.

Minimalne strumienie:

- świat/profil;
- wyprawa;
- lokalna plansza;
- puzzle/landmark;
- kosmetyka.

### Rationale — dlaczego

Jawna losowość tworzy różnorodność, a deterministyczny wynik zachowuje uczciwość gry logicznej. Osobne strumienie zapobiegają sytuacji, w której dodatkowy dźwięk lub animacja zmienia następny układ planszy.

### Konsekwencje implementacyjne

- Logika domenowa nie używa globalnego `UnityEngine.Random`.
- The same seed, initial state, and command sequence produce the same authoritative results. M3.10 validates explicit expected states/events in authored scenarios; portable replay and canonical diagnostic state hashing are deferred to M8.7 until real tester/player bug reports justify them.
- `generate → validate → build state → present` jest obowiązującym przepływem.
- Generator ma ograniczoną liczbę prób i poprawny fallback.

### Walidacja

- zwykły test seryjny obejmuje co najmniej 1000 seedów;
- bramka przed milestone'em obejmuje 10 000 seedów aktywnej konfiguracji;
- błąd zawsze raportuje seed, węzeł i przyczynę walidatora.

## 17. Skalowanie trudności

### Decyzja

Trudność jest budżetem sytuacji, nie prostą funkcją rozmiaru planszy ani samej liczby zombie. Może wzrastać przez:

- trudniejszą topologię;
- mniej bezpiecznych pozycji;
- konflikt kilku czytelnych intentów;
- nowe typy terenu;
- presję zasobów;
- mniej kompletne informacje o trasie;
- kombinacje wcześniej poznanych reguł.

### Rationale — dlaczego

Dodawanie przeciwników według jednej funkcji lub powiększanie mapy zwiększa ilość, lecz nie głębię decyzji. Budżet pozwala kontrolować, które źródła presji są łączone i unikać losowych skoków trudności.

### Konsekwencje implementacyjne

- Konfiguracja poziomu opisuje budżet i dozwolone elementy.
- Walidator zbiera metryki, m.in. długość drogi, liczbę gałęzi, presję intentów i częstotliwość fallbacku.
- Nowa reguła jest najpierw prezentowana w prostym kontekście, a dopiero później łączona z innymi.

## 18. Informacja i UI

### Decyzja

UI MUSI komunikować:

- aktualne zasoby runu;
- dwa sloty i pozostałe użycia narzędzi;
- możliwe cele aktywnej interakcji;
- intenty zombie;
- różnicę między trwałym atlasem i aktualną trasą;
- bezpośredni rezultat odkrycia nowego miejsca lub faktu.

Podstawowe informacje muszą być czytelne także przy wyłączonych animacjach.

The full-screen transition shown once at the start of a route leg displays only `Day N`; gameplay health, satiety/food, pockets, and tool HUD are hidden behind it. Day numbering is player-facing from `1`, never `0`.

During gameplay the complete board and the Food/Health resource group share the window's
horizontal center. Symmetric side reservations and distinct resource, tool and legend bands
must prevent overlap. Resource totals and retained `+X` gains use fixed frames with wrapped
text rather than clipping or shifting as digits change. Responsive camera framing must not
move authoritative grid/entity coordinates. The current pixel contract and automated versus
owner-smoke evidence are recorded in `Docs/Testing.md` under M7.7.

After M9, the persistent bottom HUD order is `Left pocket | Tool slot 1 | Tool slot 2 | Right pocket`. Tool slots are generic even if the first content set contains only an axe and a shovel.

### Rationale — dlaczego

Gra logiczna jest uczciwa tylko wtedy, gdy gracz ma dostęp do informacji potrzebnej do prognozy. Ukrywanie intentów lub kosztu akcji nie tworzy głębi; tworzy błędne założenia.

### Konsekwencje implementacyjne

- UI obserwuje stan lub zdarzenia, ale nie przechowuje własnych kopii danych.
- Sygnalizacja nie może polegać wyłącznie na kolorze lub krótkiej animacji.
- Nieznana topologia mapy pozostaje ukryta, ale dostępne w danej chwili wybory są jednoznaczne.

### 18.1. Keyboard-complete PC interaction - accepted 2026-11-03

Every player-facing menu and every available gameplay action MUST be usable from the
keyboard alone. Mouse input remains optional; it cannot be required to discover, select,
confirm, cancel or leave an available action. This applies to current and future main/pause/
settings menus, route choice, Notes/atlas/help, interaction targeting and equipment decisions,
and later inventory screens if separately activated. It does not activate deferred features.

- Menus provide visible color-based initial focus without an added focus frame, predictable
	Tab/Shift+Tab, arrows and WASD navigation (W/A previous, S/D next; accepted 2026-11-09),
	keyboard activation and Escape/back where cancellation is legal. Disabled or hidden controls
	cannot trap focus; scrolling content and settings remain operable without a pointer. Reopening
	or replacing a view restores valid focus without silently confirming a choice.
- Normal board movement and Wait remain keyboard commands. F toggles interaction mode:
	entering opens a free selection draft, and leaving cancels it without executing an action.
	Escape also cancels. E no longer opens interaction. In interaction mode, Q selects the
	previous object, E selects the next, and Space confirms the selected legal action. Multiple
	actions on one object remain explicitly keyboard-selectable. Space means Wait only in
	normal board input; no single keypress may reach both contexts.
- In interaction mode, A/D also select objects and W/S select their actions; the existing
	left/right and up/down arrows, Q/E, Tab/Shift+Tab and confirmation aliases remain available.
	The selected contextual label, target outline and target number share the authored menu
	selection color, while numbering and diamond/square shapes remain non-color cues.
- L toggles the enemy-intent legend and Home/End/Page Up/Page Down scroll it while visible.
	These are informational edges without commands, costs or changes to a locked intent;
	blocked input is not replayed later. Atlas access remains N or its book button.
- In idle walking mode, outside all menus and interaction drafts, Q faces the player's sprite
	left and E faces it right using horizontal mirroring, never a planar image rotation. This
	2026-11-05 owner correction supersedes the earlier 90-degree placeholder rendering; proper
	directional artwork is deferred to M7.21. This remains a free cosmetic action:
	no resolver call, turn, resource/charge cost, noise emission/aging, RNG use or enemy phase.
	It changes neither grid position nor gameplay facing, target availability, damage, detection
	or locked intents. Movement remains absolute WASD/arrows, not relative to visual facing.
	The input/animation gate owns when facing changes are available; menus, pause and replay cannot
	leak them into the board. Visual facing is not saved gameplay state and may reset when a board
	is recreated. The initial authored pose and movement-preserved facing remain cosmetic.
- Target/action lists use deterministic ordering and retain valid selection where possible.
	Opening, browsing and cancellation submit no gameplay command and consume no turn, resource,
	noise lifetime or enemy opportunity. Confirmation submits at most one command and uses the
	same resolver and commit-time validation as mouse activation.
- When route alternatives are west and east, the west option is physically on the left and
	the east option on the right, with matching keyboard navigation. Geography comes from
	authoritative world/edge data, not collection order or display-name sorting. Do not mislabel
	other directions to force a two-button layout, and do not auto-commit a focused route.
- Only the active input context owns navigation/confirmation. Modal menus, focus changes,
	pause, animation and board replacement must not leak movement, Wait or duplicate actions
	into gameplay. Keyboard and pointer paths produce equivalent commands and results.
- A Controls view reachable from the main and pause menus shows a readable keyboard diagram
	and associated action labels, distinguishing normal movement, targeting and menu contexts.
	It reads the same binding definitions as input; it must not invent or duplicate a stale map.
	Knowing controls is basic usability, never a discoverable fact or a progression reward.

This is an accepted product policy, not a claim that current screens already satisfy it.
M7.10-M7.13 and M7.17-M7.18 in `Docs/TechnicalRoadmap.md` own implementation and verification.
M7.19 applies the dated owner smoke corrections; M7.20-M7.21 are separate future visual tasks.
Manual interaction means work on obstacles; it does not authorize direct combat with zombies.

## 19. Zwycięstwo, śmierć i regrywalność

### Decyzja

Vertical slice ma skończony finał i jawne stany `Won` oraz `Dead`. Po każdym końcu runu gracz otrzymuje podsumowanie trasy, przyczyny porażki oraz nowych odkryć.

Metaprogresja vertical slice nie przyznaje trwałych procentowych premii do zdrowia, obrażeń, głodu ani szansy na loot.

### Rationale — dlaczego

Skończony cel nadaje podróży sens i pozwala ocenić pacing. Trwała moc mogłaby maskować problemy z czytelnością oraz zastąpić uczenie się grindem. Atlas i wiedza powinny być wystarczającym powodem kolejnej próby.

### Konsekwencje implementacyjne

- Pierwsze zwycięstwo nie wymaga pełnego atlasu.
- Powtórna wyprawa powinna mieć zarówno znane decyzje, jak i zmienione warunki.
- Skróty między runami mogą pojawić się później, ale muszą mieć jawny koszt; nie są darmowymi checkpointami.
- Daily Run lub Endless Mode są osobnymi trybami po kampanii, nie zastępstwem finału.

## 20. Zakres pierwszego vertical slice

### Decyzja

Vertical slice obejmuje:

- stały, ręcznie zaprojektowany graf około 10 dni;
- prototyp atlasu sprawdzony wcześniej na około 5 dniach;
- dwa mechanicznie różne biomy;
- zwykłe plansze 8×8;
- Shamblera i Listenera;
- jawne intenty oraz `Wait`;
- system hałasu;
- dwa sloty, siekierę i łopatę;
- landmark około dnia 5;
- finał około dnia 10;
- oddzielny profil i run;
- trwały zapis atlasu i wiedzy;
- wznowienie pomiędzy planszami;
- testy deterministyczności, walidatora i trwałości profilu.

Poza zakresem pozostają:

- kampania 30–40-dniowa;
- pełne pory roku;
- crafting i drzewka ulepszeń;
- tradycyjna walka;
- w pełni proceduralny Sokoban;
- nowy losowy makrograf przy każdym runie;
- trwałe bonusy do statystyk;
- procent ukończenia mapy;
- obowiązek odwiedzenia każdego węzła;
- pełny zapis środka planszy przed stabilizacją resolvera.
- spatial backpack, side-pocket quick use, and the M9 satiety economy; these have an accepted deferred contract but are intentionally evaluated after the no-backpack vertical slice.

### Rationale — dlaczego

Zakres zawiera wszystkie elementy potrzebne do oceny głównej obietnicy, lecz ogranicza ilość contentu i ryzyko techniczne. Każdy element spoza zakresu może zostać oceniony na podstawie danych z pełnej pętli zamiast intuicji.

## 21. Kontrakt architektury wspierającej projekt gry

### 21.1. Czysty rdzeń domenowy

#### Decyzja

Kod zasad gry nie przechowuje `GameObject`, `MonoBehaviour`, `Transform`, prefabów, colliderów ani Unity `InstanceID`.

#### Rationale — dlaczego

Reguły muszą być szybkie do testowania, odtwarzania i przeszukiwania przez solver bez uruchamiania sceny.

### 21.2. Komendy, resolver i zdarzenia

#### Decyzja

Wejście tworzy komendę, centralny resolver wylicza wynik i listę zdarzeń, a prezentacja je odtwarza.

```text
Input → PlayerCommand → TurnResolver → TurnResult + GameEvent[] → Presentation
```

#### Rationale — dlaczego

Jedna ścieżka wykonania zapobiega podwójnemu ruchowi, wielokrotnemu kosztowi i rozbieżności między AI, UI i fizyką.

### 21.3. Stabilne ID i data-driven content

#### Decyzja

Nodes, edges, route segments, resource families, item definitions, fixed tool sources, facts, tools, enemies, and archetypes have stable textual IDs. Content definitions are immutable during a run; mutable instance state is stored separately.

#### Rationale — dlaczego

Indeks listy i referencja do assetu nie są bezpiecznymi identyfikatorami save'a. Rozdzielenie definicji od instancji zapobiega współdzieleniu modyfikowalnego stanu przez dwa runy.

### 21.4. Wersjonowany i atomowy zapis

#### Decyzja

DTO profilu i runu posiadają `schemaVersion`. Zapis odbywa się przez plik tymczasowy, zastąpienie bieżącego pliku i zachowanie backupu.

#### Rationale — dlaczego

Atlas ma być najcenniejszym trwałym artefaktem gracza. Jego utrata przez przerwany zapis byłaby szczególnie dotkliwa, a rozwój contentu nie może unieważniać wszystkich profili.

### 21.5. Docelowa rola obecnych komponentów

| Obecny komponent | Docelowa odpowiedzialność | Rationale |
| --- | --- | --- |
| `GameManager` | composition root/fasada sesji | nie powinien jednocześnie posiadać danych, tur, AI, scen i UI |
| `BoardManager` | przejściowa fasada generatora, walidatora i prezentera | generowanie danych musi być oddzielone od `Instantiate` |
| `PlayerScript` | wejściowy adapter i docelowo widok gracza | zdrowie, jedzenie i zasady nie mogą zależeć od życia prefabu |
| `MovingObject` | wyłącznie animacja ruchu albo usunięcie | linecast i coroutine nie są źródłem prawdy |
| `Enemy` | widok przeciwnika | AI i cadence należą do modelu |
| `Wall` | widok przeszkody | HP i istnienie przeszkody należą do `BoardState` |
| `ManageRecords` | opcjonalny leaderboard | leaderboard nie jest repozytorium profilu ani atlasu |

## 22. Strategia testów i bramki projektowe

### Decyzja

Każda mechanika przechodzi trzy rodzaje weryfikacji:

1. **EditMode** — czyste reguły i przypadki brzegowe;
2. **PlayMode** — integracja z Unity, sceną, UI i cyklem życia;
3. **Playtest** — czy gracz poprawnie rozumie informację i podejmuje zamierzoną decyzję.

### Rationale — dlaczego

Test jednostkowy może potwierdzić poprawny ruch Listenera, ale nie sprawdzi, czy jego ikonę da się zrozumieć. Playtest może wykryć nieczytelność, ale bez testu deterministycznego trudno odtworzyć błąd. Te warstwy rozwiązują inne problemy.

### Bramka atlasu

- Gracz rozumie najpóźniej w drugim runie, co pozostaje po śmierci.
- Używa wcześniejszej wiedzy przy wyborze trasy.
- Nie interpretuje atlasu wyłącznie jako listy poziomów.
- Część testerów dobrowolnie zaczyna drugą wyprawę.
- A tester can distinguish `rumored` supply from a historical observed range and uses route length when comparing totals.
- Reloading or revisiting a depleted board never creates a false additional observation.

### Bramka intentów

- Większość testerów poprawnie przewiduje zachowanie znanego zombie.
- Intent i wykonanie zawsze korzystają z tej samej reguły.
- Porażka daje się wyjaśnić bez odwołania do ukrytego losowania.

### Bramka narzędzi

- Siekiera i łopata prowadzą do różnych decyzji.
- Każde narzędzie ma koszt lub ryzyko, nie tylko premię.
- Brak narzędzia nie tworzy losowego softlocka.

### Bramka landmarku

- Wszystkie wspierane warianty mają rozwiązanie.
- Istnieją co najmniej dwa sensowne rezultaty.
- Gracz potrafi wyjaśnić konsekwencję wybranego rozwiązania.

### M4.9 And M6.6 Owner Acceptance - 2026-11-12

The owner accepts both human gates with `Proceed` based on the available feedback from two
external testers and separate owner participation. Further recruitment, the planned 5-8-person
minimum and missing protocol-specific measurements are waived for these two cards only.
Owner participation is not a third independent tester. This is explicit acceptance of limited
evidence and remaining product risk, not a measured comprehension rate, a completed protocol
or proof of human coverage of all landmark variants. Preserve the original protocols and raw
responses; do not infer missing scores. Technical correctness requirements and unrelated gates
remain unchanged. The dated decisions are in [M4.9](Validation/M4.9.md) and
[M6.6](Validation/M6.6.md). The separately recorded M7 closeout and M7.21/M7.26 deferrals
remain unchanged; this exception does not activate another card.

### Inventory and resource-pressure gate

- No accepted or rejected path duplicates or silently loses an item.
- Players understand that one bag session allows at most two `Use`/`Discard` actions but costs one complete turn total.
- A rejected primary command consumes neither a quick-pocket item nor turn resources.
- Players use current health, satiety, free space, pockets, tools, route length, and atlas knowledge to choose between routes.
- Observed sessions show less compulsion to collect every resource and at least some deliberate food-versus-healing choices.

### Rationale wskaźników

Te bramki są hipotezami diagnostycznymi, nie statystycznym dowodem sukcesu rynkowego. Ich rolą jest zatrzymanie produkcji contentu, gdy główna informacja lub pętla nadal nie działa.

## 23. Wymagany format kart `HB-xxx`

### Decyzja

Każde zadanie implementacyjne MUSI zawierać:

```text
ID i nazwa
Powiązana sekcja kontraktu
Rationale
Obecne zachowanie
Oczekiwany rezultat
Zakres
Non-goals
Zależności
Dozwolony obszar plików
Kryteria akceptacji
Plan testów
Wpływ na save'y i kompatybilność
Wymagany handoff
```

### Rationale — dlaczego

Agent nie powinien rekonstruować intencji zadania z numeru i nazwy. `Rationale` pozwala mu rozstrzygnąć nieprzewidziany szczegół zgodnie z celem, a `Non-goals` ogranicza rozszerzanie zakresu.

### Przykład — HB-010 `RunState`

**Powiązana sekcja:** 6.1 i 6.2.

**Rationale:** uzyskać jedno autorytatywne miejsce dla danych wyprawy, niezależne od sceny i prefabu gracza. To zapobiega resetom przez cykl życia Unity, współdzieleniu danych oraz podwójnemu aktualizowaniu zasobów.

**Oczekiwany rezultat:** run można utworzyć, zmodyfikować i zresetować w czystym teście C#; widok gracza tylko prezentuje jego dane.

**Non-goals:** w tym zadaniu nie należy jeszcze implementować JSON-a, atlasu, generatora ani pełnego snapshotu planszy.

**Kryteria akceptacji:** przejście sceny zachowuje stan, nowy run go resetuje, a `PlayerScript` nie jest właścicielem zdrowia i jedzenia.

## 24. Proces zmiany kontraktu

### Decyzja

Zmiana decyzji następuje jawnie:

1. opis problemu lub wyniku playtestu;
2. proponowana zmiana;
3. alternatywy;
4. wpływ na istniejące zadania, save'y i testy;
5. aktualizacja tej sekcji lub dodanie ADR;
6. dopiero potem implementacja.

### Rationale — dlaczego

Kontrakt ma chronić spójność, ale nie może zamrozić eksperymentów. Jawny proces pozwala zmieniać kierunek na podstawie danych bez pozostawiania sprzecznych założeń w kodzie i dokumentacji.

## 25. Otwarte parametry balansowe

Poniższe wartości mają zostać ustalone przez konfigurację i playtest, a nie przez przypadkową decyzję implementatora:

- początkowe zdrowie i jedzenie;
- bazowy koszt zaakceptowanej akcji;
- liczba użyć narzędzia;
- liczba tur ręcznego karczowania lub kopania;
- zasięg hałasu siekiery;
- czas działania dołu;
- budżety trudności poszczególnych dni;
- dokładna liczba węzłów i gałęzi po prototypie pięciodniowym.
- target and supported distribution of route-segment counts per edge;
- resource-family thresholds for truthful `low` / `medium` / `high` rumors;
- individual consumable values and route supply variance after M9.

The M9 starting geometry and resource model are accepted implementation baselines, not choices for an implementer to improvise: a `3×3` main bag, two one-item side pockets, health capped at `100`, satiety capped at `200`, a normal threshold of `100`, and action costs of `1`/`2`. They remain data-driven so a later playtest decision can revise their numbers without changing ownership or atomicity.

### Rationale — dlaczego

Kontrakt definiuje znaczenie i relacje systemów. Liczby balansowe powinny być łatwe do zmiany i wynikać z obserwacji, a nie zostać przypadkowo utrwalone w kodzie jako część architektury.

## 26. Otwarte decyzje zachowania

Poniższe pytania mają status **Open**. Agent nie może rozstrzygnąć ich sam, jeżeli realizowane zadanie od nich zależy.

| ID | Pytanie | Rekomendacja robocza | Blokuje |
| --- | --- | --- | --- |
| O-001 | Czy atlas fabularnie należy do tej samej postaci, czy do schronienia i kolejnych zwiadowców? | wspólny atlas schronienia, ponieważ naturalnie tłumaczy śmierć i kolejne runy | narrację podsumowania i nowego runu |

### Decyzje rozstrzygnięte dla bieżącego zakresu

| ID | Decyzja właściciela | Warunek ponownego otwarcia |
| --- | --- | --- |
| O-002 | 2026-09-27 — po nagrodzie i koszcie najpierw rozstrzygana jest śmierć z głodu; martwy gracz nie kończy planszy, nawet jeśli akcja weszła na wyjście. | Osobna decyzja produktowa zmieniająca priorytet terminalnych wyników tej samej akcji. |
| O-003 | 2026-09-27: automatic food on entry was the pre-inventory transition. M10.5 replaces that runtime path with section 27.6's pre-command Use now / Store / Leave decision; effects still precede the preselected cost. Conscious tool pickup remains separate equipment behavior. | A separate product decision changing conscious tool pickup or section 27.6 transfer semantics. |
| O-004 | 2026-09-08 — PC jest platformą referencyjną dla vertical slice. Mobile ma zachować tę samą semantykę po ustabilizowaniu interakcji. | Osobna decyzja produktowa zmieniająca platformę referencyjną lub wymagająca równorzędnej walidacji filesystemu na mobile. |
| O-005 | 2026-08-27 — leaderboard online nie jest częścią bieżącego projektu; najpierw powstaje prywatne podsumowanie wyprawy. Usuniętej integracji Dreamlo nie przywracamy, a rotację starej wartości właściciel świadomie odkłada. | Osobna decyzja produktowa o ponownym wprowadzeniu funkcji online; wtedy wymagane są nowy model bezpieczeństwa, nowa integracja i poświadczenia, bez ponownego użycia historycznej wartości. |
| O-006 | 2026-09-09 — `Exit to Menu` zachowuje poprawny run save dla `Continue`; trwałe porzucenie jest osobną, jednoznaczną akcją. | Osobna decyzja produktowa zmieniająca oczekiwania gracza wobec wznowienia lub zamknięcia runu. |
| O-007 | 2026-09-27 — one selected edge is one numbered day and may contain a variable authored sequence of local boards; route choice and atlas return happen at reached nodes. | A product decision returning to one-board-per-day travel or changing when a day advances. |
| O-008 | 2026-09-27 — the atlas stores truthful qualitative rumors, historical completed-route resource ranges, separate partial lower bounds, and persistent icons for stable repeatable tool sources. | A product decision making ordinary loot fixed/currently guaranteed or allowing deliberately false route information. |
| O-009 | 2026-09-27 — section 27 defines the accepted spatial bag, satiety, pickup, bag-session, and quick-pocket behavior; implementation remains deferred until its roadmap gate. | A product decision changing inventory topology, action budgets, ownership, or atomic turn semantics. |

Wskazówki tras w MVP nie są decyzją otwartą: MUSZĄ być prawdziwe w odniesieniu do obserwowalnych, stabilnych cech. Mogą być niepełne, a dynamiczne warunki mogą zmienić wartość drogi, lecz gra nie wprowadza celowo fałszywego opisu.

### 26.1. Current fixed Food rewards

For the pre-M9 game, different visible food types grant different authored, fixed amounts.
The generator may choose an item type and position, but never rolls its reward or adjusts it
to meet an average. The owner-approved species correction on 2026-11-19 supersedes the
earlier M7.15 reward values, including legacy content and the Radio Tower:

| Definition ID | Existing artwork | Food gained once, before the action cost |
| --- | --- | --- |
| `ordinary.berries`, `legacy.bush-food` | Blueberries | 10 |
| `legacy.food`, `landmark.radio-tower.rations` | Raspberries | 5 |
| `ordinary.carrot` | Carrot | 15 |
| `legacy.soda` | Soda | 20 |

All four share the existing Food item-count budget: 2-5 on a normal board, or 3-4,
2-3 and 1-2 on the three opening boards. The count budget does not guarantee each type
on each board or a particular reward total. No reward is averaged or randomized.
Automatic collection on entry still precedes the one central Food cost. There is no Food
cap or satiety change. Fruit reward depends on species, never on route or landmark placement.
The correction deliberately applies when existing content is reconstructed after Continue;
already collected Food totals are not retroactively recalculated. Stable textual content IDs,
save DTO versions, layouts and seeds remain unchanged; buried caches retain their interaction.

**Accepted owner correction (2026-11-06):** In fresh ordinary version 6, berries are protected
by a real blocking, manually clearable bush (`legacy.wall`) on the same cell. They cannot be
collected by entering or interacting through the bush. Existing manual clearing or an axe cut
must remove it first; entering the cleared cell then collects the fixed blueberry reward once
(+10 Food after the accepted 2026-11-19 correction).
Cutting does not itself grant the reward. Existing work, tool, Food and noise costs apply;
bare hands remain a legal alternative and no optional tool is required for the exit. The
generator uses existing obstacle positions without increasing their count and keeps a reachable
approach to every berry bush. Versions 1-5 retain their pinned layouts and earlier supply.

### 26.2. Current first-aid use

The owner accepted this bounded pre-M9 medical rule on 2026-11-04. A concrete
`legacy.aid` kit supports the conscious `use-first-aid` interaction on its current cell
or a cardinally adjacent cell. Movement, triggers, preview and inventory do not heal.

- Each accepted use consumes that exact kit once and restores up to 10 Health, limited
	by the kit's own ceiling of 100. Excess healing is discarded, not stored.
- At 100 or more Health, use is unavailable. It does not consume the kit, Food or a turn,
	emit noise, advance enemies or reduce existing excess Health. Zero Health cannot use it.
- Healing and item removal precede the existing central cost of 1 Food. Standard
	interaction noise is strength 4, lifetime 2. Later enemy/environment/planning phases
	execute once unless existing terminal ordering, including starvation, ends resolution.
- The ordered event reports the actual applied increase; HUD feedback displays this
	amount rather than the nominal 10, without applying it again.
- Fresh ordinary configuration version 5 has a separate `medical` count budget of 0-1
	kits per board, including opening boards. The Food family and its fixed rewards are
	unchanged. No board or route guarantees a kit.
- Versions 1-4 keep their saved layouts and supply. Existing legacy kits acquire this
	supported interaction; their identity is not rewritten. Global `RestoreHealth` remains
	uncapped compatibility behavior; this rule does not silently activate the M9 Health cap.
- Continue retains the current board-boundary checkpoint/rollback policy, not exact-turn
	persistence. Uncommitted use rolls back both its effects and the reconstructed item.
	Committed resource totals are not healed again on loading or presentation recovery.

This does not enable the deferred bag, pockets, satiety, revival or a save-format reset.

## 27. Accepted future contract: route legs, atlas observations, and inventory

### 27.1. Status and migration boundary

#### Decision

The rules in this section are **Accepted design with Deferred implementation** where explicitly assigned to M9. The route-leg foundation is implemented earlier by `M3.11`–`M3.12` because board identity, generation, save, and replay depend on it.

Until the named migration card is accepted, existing implemented behavior remains authoritative. In particular, `M3.4` automatic food pickup and its fixed cost are not retroactively incorrect. When M9 begins, its cards deliberately replace that transitional food path rather than maintaining two runtime rule sets.

#### Rationale

The game must remain playable while the no-backpack vertical slice is tested. At the same time, future work must not cement node-as-board, automatic food, or unbounded resource assumptions so deeply that the later inventory becomes a rewrite.

#### Implementation consequences

- Historical `Done` cards keep their recorded scope and validation.
- New work uses follow-up migrations and explicit schema versions.
- M9 remains after the no-backpack playtest gate and does not depend on optional M8 features.

### 27.2. Route legs, local boards, and days

#### Decision

- Committing an outgoing edge starts one route leg and one player-facing day.
- The first leg is `Day 1`; no player-facing `Day 0` exists.
- A fresh run begins at `shelter.warm-up` and automatically starts the three-board
	`road.shelter-warm-up` leg to `forest.start`. The v2 opening publishes ordered segments
	`segment.shelter-warm-up.v2.entry`, `segment.shelter-warm-up.v2.stretch` and
	`segment.shelter-warm-up.v2.arrival`, all using `ordinary.board.v1` generation version 3.
	Their food-item budgets are 3-4, 2-3 and 1-2, and enemy counts are 0, 0 and 1.
	The run still starts with 100 health and 100 food, with no tool grant. This mandatory
	opening is not a route recommendation or a player route choice. Historical one-board
	`segment.shelter-warm-up.day1` saves retain their original content and resource budgets.
- Completing that opening leg commits Day 1 and only then opens the first route choice at
  `forest.start`. The chosen route therefore begins on Day 2, and the existing five-edge
  shortest path to the Radio Tower now reaches it on Day 6. This is an intentional campaign
  pacing change; all later day numbers are one greater than before.
- A run already saved at `forest.start` or on any active route leg continues from its exact
  saved boundary and is never prepended with the opening. The opening is used for New Game
  and every genuinely fresh run, including a restart after death.
- An edge owns an ordered, non-empty list of stable route-segment IDs. Different edges may have different lengths; five boards is an initial content target, not a hard-coded invariant.
- Starting a leg creates one persisted run-local `routeLegId`/traversal ID. Reusing the same directed edge later in the same run creates a different leg ID.
- Each segment creates one local board with an address containing at least run ID, route-leg ID, edge ID, stable segment ID, day number, generation version/configuration, and deterministic board seed.
- An intermediate `ExitReached` advances to the next segment without incrementing the day, marking the edge `Traversed`, marking the destination `Visited`, or opening route choice.
- Only the final segment completes the leg, commits `Traversed`, reaches the destination checkpoint, records the complete observation sample, and opens the atlas.
- In normal flow the full-screen `Day N` transition appears once before the first segment and hides the gameplay HUD. Across a crash it has explicit **at-most-once** semantics: the run checkpoints `Consumed` before rendering, so recovery may skip an interrupted intro but never repeats it.
- A landmark may be the final authored segment of an inbound leg; it does not require an additional day merely because it uses a special board template.

#### Rationale

Several short tactical situations can make one strategic route choice meaningful without enlarging the 8×8 board. Stable segment IDs also let saves, replay, fixed tool sources, and diagnostics identify the exact situation even when content order changes.

#### Implementation consequences

- `RunState` separates the last reached node/checkpoint, optional active leg with `routeLegId`, completed-day count, current day number, durable `Pending`/`Consumed` Day-transition state, and structured travel history.
- Route selection begins and persists a leg; it does not teleport the run to the destination.
- Board seeds never derive from node/day alone.
- `Continue` restores the same route segment and never repeats a consumed day transition or accepts an outcome from another leg/segment.
- Published segment IDs are migration-sensitive content IDs; reordering a list must not silently change identity.

#### Board authoring and route assignments - accepted direction 2026-11-03

The initial small visual editor includes both a local-board document and explicit assignment
to a segment of an existing route between nodes. Keep these separate: a versioned board
template owns its grid/content, while an assignment binds an existing world/version and stable
segment to a template/version/variant. The editor selects the directed edge by its endpoint
nodes, then a segment from that edge's ordered list; neither a display label nor list index is
its identity. Reuse the existing assignment format and resolve edge membership from world data
instead of inventing a second graph or duplicating topology in every template.

One template may have several assignments without sharing mutable board state at runtime.
The first workflow uses an explicit selected template/variant, not a new random pool or campaign
generator. Saving a board draft never assigns or publishes it implicitly. Assignment edits are
separate, validated, reversible drafts; deliberate publication verifies all affected references
and preserves pinned saves through explicit content versioning/compatibility. Do not mutate an
existing saved leg's segment list, template selection, seed, rewards or day count. The editor
must not change the current Radio Tower content/assignment as an incidental test operation.

M6.7-M6.10 define the bounded implementation, including route-assignment validation and isolated
play of an assigned segment through normal travel. Existing loader restrictions, such as
final-segment-only landmark placement, must be identified and any necessary minimal extension
scoped before the assignment card is Ready. This direction does not authorize a full world-graph
editor, new routes/rules, or runtime changes in the current documentation task.

#### Segment-Scoped Authoring - Accepted Amendment 2026-11-16

This amendment extends the initial final-landmark-only editor plan, not the accepted M6.8
implementation or its historical evidence. The owning hierarchy is biome -> named directed
route -> ordered segment -> generated or explicitly assigned local board. A route has both a
stable textual ID and a display name; renaming it does not change its identity or any saved
segment. Several routes share one biome's terrain/presentation definitions.

- The assignment target is one existing stable segment of a chosen route. The editor shows
	the route name, edge ID, endpoints, biome and ordered segment IDs; a name or list index is
	never a persistence key. Edge membership is derived from the existing world graph.
- An assignment selects an exact versioned board template and variant. Neither a route pool
	nor template/variant random selection is part of this workflow. Unassigned segments retain
	their existing deterministic generation and published compatibility behavior.
- Support ordinary single-exit boards as well as existing multi-outcome landmark boards.
	An ordinary authored board may occupy an intermediate or final segment of a non-landmark
	route; an intermediate segment of a route ending at a landmark is also eligible. Do not
	fake landmark outcomes or change a destination's `placeKind` to load ordinary content.
- The existing final landmark placement/selection/outcome contract remains separate and
	final-only. The current Radio Tower content and pinned-first/random-variant policy do not
	change. A special ordinary segment cannot invoke landmark completion as a shortcut.
- Intermediate completion advances only the segment. Final completion alone commits the
	day, arrival and route observations, regardless of whether the board was authored or
	generated. Assignment does not add a day or change the route's ordered segment list.
- One template may be assigned to several compatible segments; each receives a distinct full
	board address and fresh mutable state, item/tool allocation and pressure bindings.
- Compatibility checks use the resolved biome/content catalog and exact segment configuration,
	not merely matching artwork. Keep the prototype catalog explicit before M8.2; do not pretend
	that biome definitions or new palette content already exist.
- Saving a template or assignment never publishes campaign content. Initial activation and
	travel testing remain isolated. Published mappings must preserve exact old world/segment/
	configuration/template versions, seeds and existing pinned selections, including a saved
	leg before selection and a not-yet-visited segment. Missing old content fails safely rather
	than rerolling, silently falling back or rewriting a save. Any required player-format change
	needs its own versioned compatibility/migration contract before implementation.

M6.9a/b still implement isolated testing of the existing landmark format. New M6.9c defines the
ordinary-board data/compatibility contract and closed implementation paths; M6.9d implements
that adapter and extends painting/local tests. M6.10 then delivers segment assignments and
isolated travel for both supported board kinds. These remain separate gates, not permission
to bypass `LandmarkPlacement` or broaden the existing solver's supported rules. M8.1 owns
campaign route names/pacing; M8.2 owns the shared biome definitions and terrain/presentation
compatibility. The owner performs the final practical usability acceptance, not implementation
or technical diagnosis. No code, assets, save format or production publication changes here.

#### Unified Board Authoring - Accepted Amendment 2026-11-18

The owner explicitly approved a common authoring workflow after the first Editor exercise.
This supersedes the earlier split delivery prerequisites for the scope consolidated in M6.9e.
A landmark is a place's world role, not a different local rules engine or a mandatory two-exit
document type. One local board model supports an empty draft, a production-generated snapshot,
manual edits and one or more exit results. A board with one player start, an executable exit and
a realizable way to reach an exit is acceptable without generator-specific obstacle, resource,
perimeter or branch targets. Structural and gameplay validity remain mandatory; bounded solver
limits must be reported as incomplete evidence rather than unsolvability. With several exits,
one executable solution is sufficient; painting order must not choose which exit is acceptable.

Supported palette content can be painted directly; the Editor maintains its declaration and
binding metadata atomically with undo. Generation reuses the production pipeline and its own
strict preset checks, then captures an independent editable snapshot. Local Test uses the exact
edited snapshot, never a reroll. An assignment binds any compatible shared template/version/variant
to a concrete route segment or the final inbound segment of a specific landmark. The same board
may be used at several locations with independent runtime state. A landmark's existing story or
completion policy must not be inferred merely from the number of exits in its board.

Existing schema-1 Radio Tower content, pinned selections, normal generation and player-save
compatibility remain unchanged. New shared authoring data is explicitly versioned and initially
activated only in the isolated authoring sandbox. Misleading project-owned asset/prefab names
should be corrected at the asset source with GUID/reference preservation, not hidden behind a
new translation/alias dictionary. Stable persisted content identifiers are a separate compatibility
contract and are not rewritten just to rename a prefab. M6.9e owns this consolidated correction;
the owner need not accept the incomplete landmark-only workflow before it can be implemented.

#### Segment Map Pools And Resource Balance - Accepted Amendment 2026-11-22

The owner approved planning pools of maps for each existing stable route segment, with equal
entry probabilities and a seed-dependent choice retained for the started journey. This supersedes
the earlier prohibition on template/variant random selection only for this future segment-pool
workflow. Delivered exact assignments and the one-route sandbox remain unchanged until separately
authorized implementation. This amendment also requires a fast resource-balance panel in the
authoring editor; it does not implement pools, change rewards or declare a board balanced.

- A segment may use its existing generator, one exact assignment, or one explicitly published
	pool of compatible shared boards. A pool entry is an exact template ID/content version/variant
	tuple. Each distinct tuple has equal probability; duplicate tuples are invalid, not extra
	lottery tickets. A single-entry pool is a fixed choice. An absent authored binding retains
	existing generation; a configured empty, missing or invalid pool is an error, never fallback.
- Pools are segment-scoped, not route-wide or biome-wide. The same template may participate at
	several compatible segments, with independent full addresses and mutable board/tool/link state.
	Every entry must pass the owning schema, catalog, biome and segment-configuration checks before
	activation, including entries not selected by the current seed. Strict schema-1 landmark
	placement and Radio Tower's existing pinned-first/random-variant policy remain separate.
- A versioned, deterministic selection policy uses stable run/leg/traversal and segment identity,
	the run seed and the immutable pool publication. Canonical entry order makes directory order,
	UI sorting and file names irrelevant. Selection randomness is isolated from board generation,
	cosmetic RNG and accepted-command randomness; no weights, no-repeat policy or adaptive odds
	are included in the first pool implementation.
- Capture the publication and select each pooled segment when accepting a new route leg. Persist
	the complete per-leg selection plan atomically with that leg before any selected board is
	composed. A failed checkpoint publishes no usable new plan; retry preserves the same choices.
	Scene reload, Continue and later pool edits must not reroll active or unvisited segments in that
	leg. A later traversal may select again under its own stable traversal identity; a different
	seed is not guaranteed to choose a different entry.
- Retain pool/publication and exact selected content versions for old saves. Missing archived
	content is a controlled failure, not reroll or substitution. Existing fixed assignments and
	generator-backed saved legs retain their prior meaning; no ordinary choice is stored in
	`ActiveLandmark`. Before implementation, freeze versioned DTOs, selection algorithm and the
	migration/refusal policy for old active and unvisited segments. No player reset is authorized.
	New saved boards or multiple old assignment files never silently become a pool: membership
	and publication are explicit. Intermediate/final segment and day semantics stay unchanged.
- The editor offers a compact side panel for the current board/variant, the selected segment's
	pool and the selected route. It reports counts by resource/content and actual authored Food,
	nominal Health restoration, and tool instances by tool definition. Show initial charges only
	for tools with an accepted finite-use policy; the axe has a unit count and no charge total
	under section 13.2. Reuse the
	authoritative reward definitions and bindings; do not infer values from sprites or count an
	entity and its item/source metadata twice. Starting resources/equipment are shown separately.
- Show each candidate and the pool's minimum, arithmetic mean and maximum per resource for one
	selection. Route estimates sum those segment values, counting one candidate per segment, not
	every map in every pool. Label total library stock separately if shown. Per-resource extrema
	need not describe one simultaneously realizable resource bundle. Full authored totals are not
	proof of reachability, actual collected rewards, effective healing or net supply after actions.
- Generated segments contribute exact supply only from a concrete seed/address/configuration
	snapshot. Otherwise mark them unknown and label any displayed aggregate as a partial authored
	subtotal, never a complete route total or zero. Unknown/missing definitions and conditional
	rewards are explicit, not guessed. The panel updates after edits, undo/redo, variant and pool
	changes; stale/invalid values are marked and cannot masquerade as current results. It reads
	detached data without Play Mode, solver execution, RNG consumption, publication or save writes.

M6.10a owns the pool/selection/publication and save-compatibility prerequisite; M6.10b owns explicit
membership editing and deterministic sandbox travel; M6.10c owns the resource panel and aggregation
checks. M6.10a was authorized on 2026-11-22 with the bounded implementation contract below;
M6.10b/c remain Planned. Campaign activation, production content, weights, automatic balancing,
route topology editing and repair of the separate Check board TimeLimit report remain outside
this task. The owner's successful three-map Play route exercise on 2026-11-22 is evidence for the
delivered fixed-assignment workflow, not evidence that pools or resource summaries already work.

**M6.10a implementation contract (2026-11-22):** Route publication schema 1 binds exact shared
template/version/variant entries to stable world/edge/segment/configuration identities. Fixed
sources have one entry; missing sources retain the existing supported generator. Preflight is
complete before registration/selection. An append-only archive rejects changed payloads under
retained publication, template or pool identity/version keys and resolves the exact saved version.
Its pure in-memory index is not a production filesystem publisher or an Editor activation path.

Selection policy `hallowblaze.segment-pool.v1`, version 1, sorts candidate tuples ordinally by
template ID, then numerically by template version, then ordinally by variant ID. It uses a fresh
addressed PCG32 stream and the existing unbiased `NextInt(0, count)` mapping, never a shared RNG
cursor. Run schema 6 stores the full immutable `boardSelectionPlan` with the newly accepted leg
before composition; profile remains schema 2. The field is required but may be null for generated
or legacy travel. V1-v5 readers never retrofit a plan onto an old active or unvisited segment.
Failed selection/checkpoint restores the previous leg boundary; successful progress retains the
plan and completion/reset clears it. Missing exact archived content fails rather than rerolling.
The current Editor launcher and production callers do not opt into this new selector; pool UI,
persisted sandbox publication files and integrated pool travel remain M6.10b.

#### Opening-length amendment - accepted 2026-11-03

The first route choice for a genuinely fresh run MUST follow **3-5 successfully completed
local boards**, not one. This supersedes the single-board opening length above for new
opening content; M7.1 remains historical implementation evidence, not the new acceptance target.
The one-board M7.1 implementation remains historical evidence; the fixed three-board
publication and compatibility table below describe M7.9's implementation.

The opening remains one automatic Day 1 route leg with 3-5 ordered segments, not 3-5 days.
Intermediate exits advance its segment only; they never offer an early route choice, visit
`forest.start` or commit another day. The final exit alone completes Day 1 and presents the
first choice. The first selected leg still starts Day 2; extending the opening must not shift
the landmark or finale by additional days. The exact fixed count within this range, supply
and threat progression are authored configuration recorded by M7.9, not a new random roll on
Continue. This length amendment does not independently change initial resources or grant tools.

Use versioned opening content and a declared compatibility policy. Already committed opening
and other active legs retain their exact saved segment lists, seeds, resources and day counts;
do not append new boards, replay rewards or prepend the new opening to those runs. Existing
one-board saves may finish their pinned old opening; every genuinely fresh run after activation,
including a restart after death, uses the new 3-5-board opening. Preserve profile knowledge and
existing checkpoint/retry semantics; a schema change, if necessary, requires explicit migration.
M7.9 must reconcile the current implementation/compatibility table with actual validated values
when the new content is published, without rewriting historical M7.1 acceptance.

#### Opening boundaries and compatibility

| Flow | Before M7.1 | Historical M7.1 publication | Fresh runs after M7.9 |
| --- | --- | --- | --- |
| Initial reached node | `forest.start`, before Day 1 | `shelter.warm-up`, before Day 1 | Unchanged from M7.1 |
| Day 1 | First selected five-segment road | Automatic one-segment `road.shelter-warm-up` | Automatic three-segment v2 opening on the same road |
| First route choice | Before the first board | After one board and arrival at `forest.start` | After three boards and arrival at `forest.start` |
| First selected road | Day 1 | Day 2 | Day 2 |
| Shortest Radio Tower arrival | Day 5 | Day 6 | Day 6; the inbound landmark still owns the final segment |

| Committed save boundary | Continue or retry policy |
| --- | --- |
| Fresh run at `shelter.warm-up`, no active leg | Start and save the opening before publishing a board or route choice. |
| Opening leg with `Pending` intro | Keep its exact run/leg/segment/day/configuration/seed address; save `Consumed` before publishing. |
| Opening leg with `Consumed` intro | Recreate the same board without replaying the intro or allocating a second leg. |
| New v2 intermediate opening exit | Persist the next exact segment and supplies; remain in Day 1 with no arrival discovery, completed history or route choice. |
| Saved one-board `segment.shelter-warm-up.day1` leg | Retain its single segment, seed and `ordinary.board.v1` versions 1/2/3 or `legacy.board.v1` version 1. Its final exit completes Day 1 once; never append v2 segments. |
| Saved one-board opening history | Reconcile its historical count of one against the exact named v2 publication; do not rewrite the count, duplicate observations or rewards. |
| Opening completed at `forest.start` | Reconcile discovery idempotently and offer the first route choice; never repeat Day 1 or its observation sample. |
| Older run at `forest.start`, including completed-day count zero | Keep the existing checkpoint and its original day numbering; offer its routes without prepending an opening. |
| Any older active leg, including legacy generation or a selected landmark | Preserve the saved address, seed, generation/template selection, resources and day numbering. |
| Failed start, intro or completion checkpoint | Remain blocked at the last committed boundary; explicit retry cannot skip a day or complete it twice. |
| Death during the opening | Do not offer a route choice; the next fresh run starts its own opening while retaining profile knowledge. |

No run/profile schema changes or migration are required: the opening uses existing textual
node/edge/segment IDs and the existing route-leg and intro checkpoints. New Game retains its
explicit profile-reset semantics; New Run and a restart after death do not reset knowledge.
M7.6 publishes version 3 with bounded entry-safety validation for new ordinary legs. Already
saved version-1/version-2 segments retain their original identity and generation unchanged;
this version upgrade does not replay the opening or silently repair pinned old boards.

### 27.3. Route-resource knowledge and fixed tool sources

#### Decision

- Atlas resource knowledge is keyed by directed edge and stable resource-family ID, not by a destination node or UI label.
- `Rumored` supply uses truthful authored qualitative bands such as `low`, `medium`, and `high`. Thresholds are defined per resource family, and generation must stay inside the advertised band.
- `Sighted` may reveal the resource family or icon, but it does not fabricate an exact total.
- The prototype has no separate rumored road state. A known directed road may show a qualitative hint when all its published segments support the band, or the family alone when the range spans bands. These hints describe visible item supply, not guaranteed collection, effects, or historical totals. Low supply may be zero.
- One completed traversal contributes at most one sample containing the total initially observable supply across all of that leg's segments. The atlas displays the completed-sample minimum, maximum, and sample count, for example `Observed so far: 9–10 · 2 visits`.
- A death or abandoned run partway through a leg may persist only a separate lower bound such as `At least 6 · observed 3/5 boards`. Partial data never changes the completed minimum/maximum.
- Only actually revealed or observable items count. Hidden content is not leaked. Collection, leaving an item, revisiting a depleted board, or reloading does not create a new sample or change the recorded initial observation.
- The observation identity is the persisted run ID plus route-leg/traversal ID. This makes reload idempotent while allowing a later legal traversal of the same directed edge in the same run to contribute a distinct sample.
- Route length is shown separately from aggregate supply.
- A fixed tool source has a stable source ID, tool-definition ID, and physical edge-segment binding. Its atlas icon may be visually anchored to that segment or its destination node only when the owning inbound edge remains unambiguous; it must never imply availability from another route. Execution always resolves through a concrete `BoardAddress`. Multiple axe or shovel sources are allowed.
- Seeing/recognizing a fixed source permanently reveals its atlas icon; pickup is not required. The source is guaranteed once per new run after it is authored as fixed. Taking it marks only current-run availability as `taken`; the profile icon remains.
- No fixed or random tool source may be required for a mandatory exit.

#### Rationale

The atlas becomes tangible metaprogression when repeated travel improves a useful record, but it must remain honest about variation. Historical ranges create informed choices without converting dynamic loot into a promise. Stable tool icons reward discovery more strongly because their authored repeatability is explicit.

#### Implementation consequences

- `ProfileState` owns typed observation aggregates and discovered source IDs.
- The active leg owns its observation accumulator and current-run taken-source state.
- `BoardState` owns concrete item/tool entities.
- Facts about tool mechanics remain separate from knowledge of tool-source locations.
- Atlas queries choose among rumor, partial lower bound, completed historical range, and current-run taken state; UI does not infer these from prose.

### 27.4. Item definitions, instances, and inventory topology

#### Decision

- Every run starts with a spatial backpack whose main area is a fixed `3×3` grid. The initial M9 configuration starts it empty; future starting contents remain explicit run configuration rather than hidden UI state.
- Carried consumable items are rectangular and have immutable definition IDs plus run-local instance IDs.
- Initial M9 supports fixed orientation only: no rotation, irregular shapes, or stacks. A berry bundle is one `1×1` item rather than a stack system.
- **Stone-only amendment (2026-11-30):** Section 12.1 permits `1x1` stone piles of `1..5` units in the main grid or one side pocket. All other items retain quantity `1`; the existing topology and two tool slots are unchanged.
- Two side pockets each hold exactly one eligible item. A pocket item must be `QuickPocketEligible`, one cell wide, and one to three cells tall; a `1×1` item still occupies the whole pocket.
- The two generic tool slots remain separate from the bag and pockets.
- Initial M9 has no bag expansion, weight, crafting, spoilage, rarity affixes, or drop-to-ground command.

#### Rationale

The small grid makes packing a readable resource decision without turning the game into warehouse management. Separate quick pockets create preparation choices, while separate tools preserve their existing charge/equipment semantics.

#### Implementation consequences

- `ItemDefinition` contains stable ID, footprint, resource family/category, pocket eligibility, and use-effect ID.
- `ItemInstanceState` contains instance identity and only mutable per-instance data.
- `InventoryState` contains placements and the left/right pocket references; it contains no Unity objects.
- Placement validation rejects overlap, out-of-bounds anchors, duplicate instances, and incompatible pockets.
- Inventory contents reset with `RunState` and never become profile power.

### 27.5. Health, satiety, and consumable effects

#### Decision

- M9 uses `Satiety` as the single runtime resource, displayed to players as `Food`.
- Health is clamped to `0..100` and can never be healed above `100`.
- Satiety is clamped to `0..200` and starts at `100` in the initial M9 balance configuration.
- Every accepted board command, including `Move`, `Wait`, interaction, tool use, and inventory management, pays the resource cost. Rejected commands remain free.
- The cost tier is sampled from satiety at the start of the command: `1` at `0..100`, `2` above `100`. Consumable effects resolve before that already-selected cost. Therefore eating from `100` to `150` still costs `1` for that turn; the next accepted command costs `2` while satiety remains above `100`.
- Reaching zero satiety follows the existing starvation priority. Excess healing or satiety beyond its cap is wasted rather than stored elsewhere.
- Item effects are data-driven domain operations; an item may intentionally be weak as long as its effect is legible.

#### Rationale

Health cannot be banked for an unknown future injury, while food can be carried or deliberately converted into inefficient short-term buffer. This makes food-versus-healing routes depend on the player's current condition and bag layout without adding combat statistics.

#### Implementation consequences

- The migration renames the one authoritative runtime field; it does not keep synchronized `Food` and `Satiety` copies.
- Cost policy and caps live in configuration/domain code, not UI.
- Events expose the chosen cost tier and capped/wasted effect for clear presentation and replay.

### 27.6. Ground-item pickup

#### Decision

- Entering a tile with a consumable offers `Use now`, `Store`, or `Leave` as the decision that completes the same movement turn.
- An accepted interaction that reveals a consumable, such as opening a shovel cache, creates one concrete ground item instance and uses the same `Use now` / `Store` / `Leave` transfer contract within that interaction turn; it never calls a raw resource restore that bypasses item ownership.
- `Use now` remains available when the bag is full if the effect itself is legal. `Store` is unavailable when no valid placement exists.
- The item is removed from `BoardState` only after a successful use or transfer.
- `Leave`, an invalid choice, or lack of capacity leaves the same item instance on the ground.
- The prompt is triggered by entry, not by standing on the tile. To try again, the player must step off and re-enter, paying the normal turns and enemy phases.
- A consciously accepted tool pickup follows the separate equipment flow: free slot, or `Replace`/`Leave` when full.
- Discarding a carried item destroys it permanently and never places it on the current tile.

#### Rationale

Pickup should create an immediate resource decision without silently deleting rewards or pausing the resolver halfway through a committed move. Re-entry gives the player a recoverable choice, but its tactical cost prevents free repeated prompts.

#### Implementation consequences

- The submitted command contains the movement and pickup choice as one atomic intent; a presentation modal does not mutate domain state.
- Board-to-run transfer is all-or-nothing and cannot duplicate an item after stale input, reload, or rapid submit.

### 27.7. Backpack session

#### Decision

- Pressing `B` opens a modal inventory draft. Leaving it through `Finish`, including a no-op finish, submits one `ManageInventoryCommand` and costs exactly one complete turn.
- Within that one session the player may perform at most two ordered item actions. Each action is either `Use` or permanent `Discard`; any mix of zero, one, or two is legal.
- Reorganizing any number of remaining items between the main grid and side pockets is included in the same turn and does not consume the two-action budget.
- The command carries the expected inventory revision, its ordered actions, and the final layout. The resolver validates the entire proposal before the first mutation and commits it atomically.
- Every accepted `ManageInventoryCommand`, including a no-op finish, increments the inventory revision exactly once so duplicate submission becomes stale.
- Invalid or stale proposals apply nothing and consume no turn or resources.
- One accepted bag session produces one resource cost and one enemy/environment phase, never one phase per used item.
- Quick-pocket use cannot be combined with `ManageInventoryCommand`. Items placed into pockets become quick-usable only after the bag turn fully resolves.

#### Rationale

One opening must be meaningful enough to justify a valuable turn. Two item actions allow combinations such as food plus medicine after danger without permitting an unlimited heal/eat pause before enemies react. Atomic final-layout submission keeps save, replay, and rollback behavior comprehensible.

#### Implementation consequences

- UI maintains only a draft; authoritative inventory changes on accepted command completion.
- After a successful open there is no normal free close path: `Finish`, including a no-op finish, pays the one-turn cost. The UI communicates that consequence before confirmation.
- A third use/discard is disabled and rejected by domain validation if submitted anyway.

### 27.8. Quick-pocket composite turns

#### Decision

- At most one item from either side pocket may be attached to an otherwise ordinary accepted non-inventory command.
- Supported primary actions include `Move`, `Wait`, legal interactions, and legal tool use where their command contract allows the modifier.
- The item effect and primary action form one atomic turn with one resource cost and one enemy/environment phase.
- A rejected or stale primary command consumes neither the pocket item, turn, satiety, nor tool charge.
- Quick use is never combined with a bag session. Using both pockets requires two accepted ordinary turns; the player may attach a pocket item to `Wait` when no movement or interaction is desired.

#### Rationale

Pockets reward preparation by avoiding an extra bag-opening turn, but the one-item limit preserves enemy response and prevents front-loading both pockets plus two bag actions before a single hostile phase.

#### Implementation consequences

- Quick use is a command modifier/envelope, not an independently resolved zero-time command.
- Validation covers item eligibility, pocket ownership, primary command validity, and all-or-nothing consumption.

### 27.9. Persistence, replay, UI, and validation

#### Decision

- Route-leg, atlas-observation, and inventory changes use separate versioned DTO migrations with stable textual IDs.
- The run save includes active route address/accumulator, durable Day-transition status, item instances, bag placements, pockets, tool instances, health, and satiety once their owning cards ship.
- Tool instances, backpack contents and side-pocket contents never transfer to a new run after death or another terminal run end. Continue and ordinary travel retain the current run's inventory; profile knowledge remains independent, as specified in section 13.1.
- The profile save includes typed observation aggregates and discovered fixed-source IDs.
- Mid-board snapshot, when implemented, captures only a completed turn; modal pickup and bag drafts are never persisted.
- Portable diagnostic replay is deferred to M8.7 until real testers/players need transferable bug recordings. Until that capability is accepted, each mechanic owns explicit deterministic command-scenario tests; save migrations, generation, and inventory do not require a replay format or canonical diagnostic hash.
- Once implemented, replay uses a versioned tagged-command format. Its independently declared coverage inventory, capture/restore, codec, and canonical hash expand together whenever authoritative route, resource, tool, or inventory state is added; unknown command types and unsupported versions fail explicitly. It reuses the gameplay controller and rules rather than providing a second decision engine.
- Diagnostic recording is optional and limited to Editor/Development builds. Normal release gameplay performs no replay snapshot capture, diagnostic state hashing, history accumulation, or replay file writes. Development recording is bounded and opt-in; its cost and disabled-path behavior require measurement before acceptance. This restriction does not disable normal gameplay validation, generation, or player-save operations.
- The route-choice view shows current health, satiety, predicted cost tier, free bag capacity, pocket/tool status, route length, rumor or historical resource range, and fixed-source knowledge without calculating a single “best route” score.

#### Rationale

These features cross `ProfileState`, `RunState`, and `BoardState`; save compatibility and deterministic scenario coverage therefore belong to each mechanic, not cleanup after UI. Portable replay adds a separate state-description maintenance cost and is justified only when someone needs to transfer and reproduce real bug reports. Showing both current need and historical route knowledge is what turns inventory pressure into a strategic choice.

#### Validation

- Round-trip and migration tests cover empty, full, partially filled, and invalid inventories plus active and completed route legs.
- Explicit deterministic scenarios cover pickup, two-action bag sessions, quick use, route-segment advance, complete/partial atlas samples, and fixed-source collection. After M8.7 is accepted, the same mechanics also extend portable replay/version/hash coverage; M8.7 initially inventories every mechanic already shipped.
- Property tests prove no overlap, duplicate placement, false rumor band, duplicated observation sample, or mandatory tool softlock.
- PlayMode tests cover modal input locks, one enemy phase per accepted composite command, Day transition HUD hiding, and `Continue` at route boundaries.
- Playtests compare the no-backpack baseline with M9 using the inventory gate in section 22.

## Appendix A — obserwowane ograniczenia obecnej implementacji

Ta sekcja jest opisowa i wyjaśnia, dlaczego fundamenty pojawiają się przed rozbudową contentu.

- `PlayerScript.AttemptMove()` wywołuje bazową próbę ruchu, a następnie ponownie `Move`, co może powodować podwójne rozstrzygnięcie jednej komendy.
- Zdrowie i jedzenie są kopiowane między `PlayerScript` i `GameManager`, między innymi przez `OnDisable`, zamiast posiadać jednego właściciela.
- `GameManager` łączy cykl sceny, numer dnia, AI, UI i stan zasobów.
- `MovingObject` używa `Physics2D.Linecast` jako autorytatywnej reguły ruchu.
- `BoardManager` generuje wyłącznie pola wewnętrzne, zostawiając wolny obwód planszy, oraz miesza generowanie danych z `Instantiate`.
- Losowość rozgrywki korzysta z globalnego `UnityEngine.Random`.
- `Wall` przechowuje autorytatywne HP w komponencie widoku.
- Brakuje jawnego stanu zwycięstwa; istnieje głównie rosnący licznik dni i game over.
- Historyczna integracja `ManageRecords` zawierała prywatny identyfikator leaderboardu. Bieżący klient nie zawiera transportu ani tej wartości i działa wyłącznie offline. Właściciel 2026-08-27 świadomie odłożył rotację do ewentualnego powrotu funkcji online; nie oznacza to technicznego unieważnienia starej wartości, dlatego nie wolno jej ponownie użyć, a publiczne udostępnienie historii nadal wymaga osobnej akceptacji ryzyka albo oczyszczenia historii i unieważnienia po stronie usługi.
- Po HB-000E sceny, prefaby, animacje i wspierane ustawienia projektu są zapisane jako Unity YAML. Jedynym znanym binarnym wyjątkiem w `ProjectSettings` pozostaje legacy `NetworkManager.asset`, którego publiczny workflow Unity `6000.3.21f1` nie konwertuje; nie stanowi on bariery dla diffu assetów gry.
- Repozytorium Git znajduje się katalog wyżej niż projekt Unity, natomiast główny `.gitignore` używa wzorców zakotwiczonych tak, jakby leżał w katalogu projektu. W efekcie wygenerowane katalogi projektu mogą nie być prawidłowo ignorowane.

### Rationale — dlaczego ta lista istnieje

Zadania fundamentowe nie są abstrakcyjnym „przepisywaniem na czysto”. Każde usuwa konkretną przeszkodę dla trwałego atlasu, deterministycznych tur, automatycznych testów albo bezpiecznej pracy wieloagentowej.
