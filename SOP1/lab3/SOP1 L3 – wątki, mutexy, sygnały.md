# SOP1 L3 – wątki, mutexy, sygnały

Dec 15, 2026 · @Tymon

## Wątki: tworzenie, czekanie, odłączanie

Wątek tworzy się przez `pthread_create`, a jego zakończenia czeka się przez `pthread_join`. Funkcje `pthread_*` **zwracają kod błędu** (0 = OK) i nie ustawiają `errno`.

```c
int pthread_create(pthread_t *tid, const pthread_attr_t *attr,
                   void *(*start)(void *), void *arg);
int pthread_join(pthread_t tid, void **retval);
int pthread_detach(pthread_t tid);
pthread_t pthread_self(void);
void pthread_exit(void *retval);
```

- `attr = NULL` oznacza atrybuty domyślne (wątek joinable).
- Argument przekazuje się jako `void *`. Zwykle jest to wskaźnik na **osobną strukturę dla każdego wątku** (`id`, `seed`, wskaźniki na dane współdzielone).
- `pthread_join` czeka na **konkretny** wątek; nie ma odpowiednika „czekaj na dowolny”.
- Wynik zwraca się przez pole w strukturze argumentów albo przez wskaźnik na pamięć z `malloc`. **Nigdy** nie zwracaj adresu zmiennej lokalnej wątku, bo jego stos znika.
- Wątek detached (`pthread_detach(tid)`, samoodłączenie przez `pthread_detach(pthread_self())` albo atrybut `PTHREAD_CREATE_DETACHED` z `pthread_attr_init`/`pthread_attr_setdetachstate`/`pthread_attr_destroy`) nie da się już dołączyć przez join. Podwójne odłączenie to UB.
- Tablica struktur na stosie jest OK tylko przy ograniczonej liczbie wątków; przy dużej liczbie użyj `malloc`.
- Kompilacja: `gcc -Wall -pthread` (linkowanie z `-lpthread`).

Makro do błędów `pthread_*`, bo `ERR` oparte na `errno` tu nie działa:

```c
#define ERR_P(code, source) \
    (errno = (code), perror(source), exit(EXIT_FAILURE))

int r;
if ((r = pthread_create(&tid, NULL, stage, &args[i])))
    ERR_P(r, "pthread_create");
```

## Losowanie i czas

W wątkach losuje się przez `rand_r(&seed)` z **osobnym ziarnem dla każdego wątku**. Zwykłe `rand()` współdzieli stan i nie jest bezpieczne wielowątkowo.

```c
srand(time(NULL));                 // raz, w main, PRZED utworzeniem wątków
args[i].seed = rand();             // każdy wątek dostaje własne ziarno

// w wątku:
int idx  = rand_r(&a->seed) % n;                         // [0, n)
int ms   = MIN + rand_r(&a->seed) % (MAX - MIN + 1);     // [MIN, MAX]
int coin = rand_r(&a->seed) % 2;                         // p = 0.5
```

Sen w milisekundach przez `nanosleep`:

```c
void msleep(unsigned ms) {
    struct timespec ts = { ms / 1000, (ms % 1000) * 1000000L };
    if (nanosleep(&ts, NULL)) ERR("nanosleep");
}
```

Inne funkcje czasu z labu:

| Funkcja | Do czego |
| --- | --- |
| `nanosleep(&req, &rem)` | uśpienie z dokładnością do ns; przerwane sygnałem zwraca -1 i `EINTR`, a w `rem` zostaje reszta |
| `clock_gettime(CLOCK_REALTIME, &ts)` | bieżący czas; różnica dwóch `timespec` = sekundy + nanosekundy |
| `clock_getres(clk, &ts)` | rozdzielczość zegara |
| `alarm(sec)` | jednorazowy `SIGALRM` po `sec` sekundach; trzeba go nastawiać ponownie |
| `sleep(sec)` | uśpienie w sekundach |

## Mutexy

Mutex chroni sekcję krytyczną: w danej chwili tylko jeden wątek może go trzymać. Typowe układy to jeden mutex na cały zasób, jeden na każdy element tablicy (większa równoległość) albo osobny mutex na flagę stanu.

```c
pthread_mutex_t m = PTHREAD_MUTEX_INITIALIZER;   // tylko przy definicji

int pthread_mutex_init(pthread_mutex_t *m, const pthread_mutexattr_t *attr);
int pthread_mutex_destroy(pthread_mutex_t *m);
int pthread_mutex_lock(pthread_mutex_t *m);      // blokuje, aż mutex będzie wolny
int pthread_mutex_trylock(pthread_mutex_t *m);   // nie czeka: 0 albo EBUSY
int pthread_mutex_unlock(pthread_mutex_t *m);
```

Tablica mutexów (np. po jednym na element) wymaga `pthread_mutex_init` w pętli, bo `mutexes[i] = PTHREAD_MUTEX_INITIALIZER;` się nie kompiluje:

```c
pthread_mutex_t *mtx = malloc(n * sizeof *mtx);
for (int i = 0; i < n; i++)
    pthread_mutex_init(&mtx[i], NULL);
/* ... */
for (int i = 0; i < n; i++)
    pthread_mutex_destroy(&mtx[i]);
free(mtx);
```

`trylock` przydaje się, gdy zajęty zasób nie ma blokować wątku, tylko zmienić jego zachowanie:

```c
int got = 0;
int r = pthread_mutex_trylock(&res_mtx);
if (r == 0)          got = 1;                    // zasób nasz
else if (r == EBUSY) printf("zasób zajęty\n");  // robimy coś innego
else                 ERR_P(r, "trylock");
/* ... praca ... */
if (got) pthread_mutex_unlock(&res_mtx);
```

Zasady:

- **Nie kopiuj mutexów** (POSIX tego zabrania). Przekazuj wątkom wskaźniki.
- Odblokowuje tylko ten wątek, który zablokował. Inaczej UB.
- Ponowne `lock` tego samego mutexu przez ten sam wątek = zakleszczenie.
- Kilka mutexów naraz blokuj **zawsze w tej samej kolejności** (np. rosnąco po indeksie).
- Sekcja krytyczna jak najkrótsza. Sen pod mutexem tylko wtedy, gdy zasób ma być zajęty przez cały ten czas.
- Mniej mutexów = prostszy kod, ale mniejsza równoległość; same operacje na mutexach też kosztują.

## Sygnały w wątkach

Na labie obowiązuje nowy model: **blokujesz sygnały we wszystkich wątkach, a jeden dedykowany wątek odbiera je przez `sigwait`** i informuje resztę przez zmienną współdzieloną chronioną mutexem. Stary model z handlerami (`sigaction`) przerywa wywołania (`EINTR`), wymaga zmiennych globalnych, a `sigprocmask` w programie wielowątkowym jest niezdefiniowane.

```c
int pthread_sigmask(int how, const sigset_t *set, sigset_t *oldset);
int sigwait(const sigset_t *set, int *sig);
int sigemptyset(sigset_t *set);
int sigaddset(sigset_t *set, int signo);
int kill(pid_t pid, int sig);
int pthread_kill(pthread_t tid, int sig);
```

- `how`: `SIG_BLOCK` dodaje sygnały z `set` do maski, `SIG_UNBLOCK` usuwa, `SIG_SETMASK` ustawia maskę dokładnie na `set`.
- Nowe wątki **dziedziczą maskę**, więc blokuj w `main` **przed** `pthread_create`. Wątek bez blokady dostałby sygnał i wykonał domyślną akcję (dla `SIGINT` zakończenie procesu).
- `sigwait` śpi, aż przyjdzie któryś sygnał z `set`, i zapisuje jego numer w `*sig`. Zwraca kod błędu, nie ustawia `errno`.
- `kill(pid, sig)`: `pid > 0` proces, `0` grupa nadawcy, `-1` wszystkie dozwolone, `< -1` grupa `|pid|`; `sig = 0` tylko sprawdza.
- `pthread_kill(tid, sig)` wysyła sygnał do konkretnego wątku.

Szkielet wątku sygnałowego ustawiającego flagę stop:

```c
typedef struct {
    pthread_mutex_t mtx;
    int stop;
} stop_t;

void *signal_thread(void *arg) {
    stop_t *st = arg;
    sigset_t set;
    sigemptyset(&set);
    sigaddset(&set, SIGINT);
    int sig;
    if (sigwait(&set, &sig)) ERR("sigwait");     // czekamy na Ctrl+C
    pthread_mutex_lock(&st->mtx);
    st->stop = 1;
    pthread_mutex_unlock(&st->mtx);
    return NULL;
}

// main:
sigset_t set;
sigemptyset(&set);
sigaddset(&set, SIGINT);
pthread_sigmask(SIG_BLOCK, &set, NULL);         // PRZED tworzeniem wątków
```

Wątki robocze sprawdzają flagę pod mutexem przed rozpoczęciem kolejnej jednostki pracy, więc bieżąca praca kończy się normalnie. Jeśli program ma czekać na sygnał nawet po zakończeniu pracy, `main` robi `pthread_join` także na wątku sygnałowym, który kończy się dopiero po sygnale.

## Anulowanie wątków i cleanup handlers

`pthread_cancel` prosi wątek o zakończenie. W domyślnym trybie wątek kończy się dopiero w punkcie anulowania (np. `nanosleep`, `sigwait`, `pthread_join`; lista w `man 7 pthreads`).

```c
int pthread_cancel(pthread_t tid);
int pthread_setcancelstate(int state, int *old);   // PTHREAD_CANCEL_ENABLE | DISABLE
int pthread_setcanceltype(int type, int *old);     // PTHREAD_CANCEL_DEFERRED | ASYNCHRONOUS
void pthread_cleanup_push(void (*routine)(void *), void *arg);
void pthread_cleanup_pop(int execute);
```

- `PTHREAD_CANCEL_DEFERRED` (domyślny) jest bezpieczny. `ASYNCHRONOUS` może zabić wątek w dowolnym miejscu, np. z zablokowanym mutexem.
- Cleanup handlery wykonują się przy anulowaniu lub `pthread_exit`, w odwrotnej kolejności dodania. Typowo zwalniają mutex lub zmniejszają licznik.
- `pthread_cleanup_pop(1)` zdejmuje handler i go wykonuje, `pop(0)` tylko zdejmuje. Każdy `push` musi mieć `pop` w tym samym bloku `{}` (to makra).
- `pthread_join` na anulowanym wątku zwraca w `retval` wartość `PTHREAD_CANCELED`.

```c
pthread_mutex_lock(&m);
pthread_cleanup_push(unlock_mutex, &m);   // gdyby nas anulowano w trakcie
msleep(1000);                              // punkt anulowania
pthread_cleanup_pop(1);                    // normalnie: zdejmij i odblokuj
```

## Typowy szkielet programu z wątkami i sygnałami

Większość zadań z L3 to ten sam schemat: wątki robocze ze wspólnymi danymi pod mutexami, jeden wątek sygnałowy z `sigwait` i `main`, który wszystko tworzy, czeka i sprząta.

1. `main` parsuje argumenty (`strtol`, sprawdzanie zakresów) i woła `srand(time(NULL))`.
2. Alokuje dane współdzielone i inicjalizuje mutexy (`pthread_mutex_init` w pętli).
3. Blokuje sygnały przez `pthread_sigmask(SIG_BLOCK, …)`, **przed** utworzeniem wątków.
4. Wypełnia strukturę argumentów dla każdego wątku: `id`, `seed = rand()`, wskaźniki na dane i mutexy.
5. Tworzy wątki robocze i wątek sygnałowy (`pthread_create`).
6. Woła `pthread_join` na wszystkich wątkach.
7. Sprząta: `pthread_mutex_destroy`, `free`.

```c
typedef struct {
    int id;
    unsigned seed;
    int *data;                 // dane współdzielone
    pthread_mutex_t *mtx;      // mutexy do nich
    stop_t *st;                // flaga stop + jej mutex
} targs_t;

void *worker(void *arg) {
    targs_t *a = arg;
    for (int i = 0; i < ITER; i++) {
        pthread_mutex_lock(&a->st->mtx);
        int stop = a->st->stop;
        pthread_mutex_unlock(&a->st->mtx);
        if (stop) break;

        int k = rand_r(&a->seed) % N;
        pthread_mutex_lock(&a->mtx[k]);
        /* praca na a->data[k] */
        pthread_mutex_unlock(&a->mtx[k]);
    }
    printf("[%d] koniec\n", a->id);
    return NULL;
}
```

## Pułapki

- `rand()` zamiast `rand_r()` w wątkach.
- Sygnały zablokowane dopiero po `pthread_create`: wątki ich nie dziedziczą i Ctrl+C zabija proces.
- `ERR`/`perror` po funkcji `pthread_*` bez ustawienia `errno` na zwrócony kod.
- Zwracanie z wątku adresu zmiennej lokalnej.
- Przypisanie `PTHREAD_MUTEX_INITIALIZER` do elementu tablicy (to tylko inicjalizator przy definicji).
- Kopiowanie mutexu lub struktury z mutexem przez wartość.
- Wspólna flaga czytana bez mutexu (albo bez `atomic`).
- Zapomniany `unlock` na ścieżce `break`/`return`/błędu.
- Busy waiting w pętli zamiast `pthread_join`, `sigwait` lub zmiennej warunkowej.
- `atoi` bez kontroli błędów: zwraca 0 dla śmieci, lepiej `strtol` z `endptr`.

## Ściąga funkcji

| Funkcja | Co robi | Zwraca |
| --- | --- | --- |
| `pthread_create(&tid, attr, fn, arg)` | tworzy wątek | 0 / kod błędu |
| `pthread_join(tid, &ret)` | czeka na wątek, odbiera wynik | 0 / kod błędu |
| `pthread_detach(tid)` | odłącza wątek (bez join) | 0 / kod błędu |
| `pthread_self()` | id bieżącego wątku | `pthread_t` |
| `pthread_exit(ret)` | kończy bieżący wątek | — |
| `pthread_mutex_init(&m, NULL)` / `_destroy(&m)` | tworzy / niszczy mutex | 0 / kod błędu |
| `pthread_mutex_lock(&m)` / `_unlock(&m)` | zajmuje (czeka) / zwalnia | 0 / kod błędu |
| `pthread_mutex_trylock(&m)` | próbuje zająć bez czekania | 0 lub `EBUSY` |
| `pthread_sigmask(how, &set, &old)` | maska sygnałów wątku | 0 / kod błędu |
| `sigwait(&set, &sig)` | czeka na sygnał z `set` | 0 / kod błędu |
| `sigemptyset(&s)` / `sigaddset(&s, sig)` | buduje zbiór sygnałów | 0 / -1 + `errno` |
| `kill(pid, sig)` / `pthread_kill(tid, sig)` | wysyła sygnał do procesu / wątku | 0 / -1 lub kod |
| `alarm(sec)` | jednorazowy `SIGALRM` | sekundy pozostałe z poprzedniego |
| `pthread_cancel(tid)` | prosi o anulowanie | 0 / kod błędu |
| `pthread_setcancelstate` / `_setcanceltype` | stan / typ anulowania | 0 / kod błędu |
| `pthread_cleanup_push(fn, arg)` / `_pop(exec)` | handler sprzątający | makra |
| `rand_r(&seed)` | liczba losowa, stan w `seed` | `int` |
| `nanosleep(&req, &rem)` | sen z dokładnością do ns | 0 / -1 + `errno` |
| `clock_gettime(clk, &ts)` | bieżący czas | 0 / -1 + `errno` |

Źródło: [SOP1 L3 – Wątki, mutexy i sygnały](https://sop.mini.pw.edu.pl/pl/sop1/lab/l3/#mutex)
