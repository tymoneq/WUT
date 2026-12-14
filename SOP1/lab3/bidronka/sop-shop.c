#include <pthread.h>
#include <signal.h>
#include <stdatomic.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <sys/wait.h>
#include <time.h>
#include <unistd.h>

#define MAXWORKERS 17
#define MAXPRODUCTS 256
#define ERR(source)                                                \
  (perror(source), fprintf(stderr, "%s:%d\n", __FILE__, __LINE__), \
   exit(EXIT_FAILURE))

#define HANDLE_ERR(func)                                                       \
  ({                                                                           \
    int __result = func;                                                       \
    if (__result) {                                                            \
      fprintf(stderr, #func);                                                  \
      fprintf(stderr, ": %s %s:%d\n", strerror(__result), __FILE__, __LINE__); \
      exit(EXIT_FAILURE);                                                      \
    }                                                                          \
  })

#define SWAP(x, y)     \
  do {                 \
    typeof(x) __x = x; \
    typeof(y) __y = y; \
    x = __y;           \
    y = __x;           \
  } while (0)

void usage(int argc, char* argv[]) {
  printf("%s N M\n", argv[0]);
  printf("\t8 <= N <= 256 - number of products\n");
  printf("\t1 <= M <= 16 - number of workers\n");
  exit(EXIT_FAILURE);
}
struct shop {
  int products[MAXPRODUCTS];
  pthread_mutex_t mutexes[MAXPRODUCTS];
  int n;
};

struct worker {
  unsigned int worker_id;
  unsigned int seed;
  pthread_t thread_pid;
  struct shop* shop;
  volatile atomic_int* flag;
  sigset_t* mask;
};

void shuffle(int* shop, int n) {
  for (int i = n - 1; i > 0; i--) {
    int j = rand() % (i + 1);
    SWAP(shop[i], shop[j]);
  }
}

void print_shop(int* shop, int n) {
  for (int i = 0; i < n; i++)
    printf("%3d ", shop[i]);
  printf("\n");
}

void ms_sleep(unsigned int milli) {
  time_t sec = (int)(milli / 1000);
  milli = milli - (sec * 1000);
  struct timespec ts = {0};
  ts.tv_sec = sec;
  ts.tv_nsec = milli * 1000000L;
  if (nanosleep(&ts, &ts))
    ERR("nanosleep");
}

void* worker(void* arg) {
  struct worker* curr_worker = (struct worker*)arg;
  printf("Worker %d: Reporting for the night shift!\n", curr_worker->worker_id);

  while (1) {
    int left = rand_r(&curr_worker->seed) % curr_worker->shop->n;
    int right = rand_r(&curr_worker->seed) % curr_worker->shop->n;
    while (left == right) {
      right = rand_r(&curr_worker->seed) % curr_worker->shop->n;
    }
    if (left > right) {
      SWAP(left, right);
    }
    ms_sleep(100);
    pthread_mutex_lock(&(curr_worker->shop->mutexes[left]));
    pthread_mutex_lock(&(curr_worker->shop->mutexes[right]));
    if (curr_worker->shop->products[left] >
        curr_worker->shop->products[right]) {
      SWAP(curr_worker->shop->products[left],
           curr_worker->shop->products[right]);
    }
    pthread_mutex_unlock(&(curr_worker->shop->mutexes[right]));
    pthread_mutex_unlock(&(curr_worker->shop->mutexes[left]));

    if (*curr_worker->flag == 1) {
      printf("Worker %d ended work because of signal\n",
             curr_worker->worker_id);
      return NULL;
    }
  }

  return NULL;
}

void handle_alarm(struct worker* worker) {
  print_shop(worker->shop->products, worker->shop->n);
}
void block_all_shelves(struct worker* worker) {
  for (int i = 0; i < worker->shop->n; i++)
    HANDLE_ERR(pthread_mutex_lock(&worker->shop->mutexes[i]));
}
void free_all_shelves(struct worker* worker) {
  for (int i = worker->shop->n-1; i >= 0; i--)
    HANDLE_ERR(pthread_mutex_unlock(&worker->shop->mutexes[i]));
}

void* sig_handler(void* arg) {
  struct worker* curr_worker = (struct worker*)arg;
  int signo;
  alarm(1);
  while (1) {
    HANDLE_ERR(sigwait(curr_worker->mask, &signo));
    switch (signo) {
      case SIGINT:
        *(curr_worker->flag) = 1;
        return NULL;
      case SIGALRM:
        block_all_shelves(curr_worker);
        handle_alarm(curr_worker);
        alarm(1);
        free_all_shelves(curr_worker);
        break;
      case SIGUSR1:
        block_all_shelves(curr_worker);
        shuffle(curr_worker->shop->products, curr_worker->shop->n);
        free_all_shelves(curr_worker);
        break;
    }
  }

  return NULL;
}

int main(int argc, char* argv[]) {
  if (argc != 3) {
    usage(argc, argv);
  }
  int number_of_products = atoi(argv[1]);
  int number_of_workers = atoi(argv[2]);

  if (number_of_products < 8 || number_of_products > 256) {
    usage(argc, argv);
  }
  if (number_of_workers < 1 || number_of_workers > 16) {
    usage(argc, argv);
  }
  sigset_t newMask, oldMask;
  sigemptyset(&newMask);
  sigaddset(&newMask, SIGINT);
  sigaddset(&newMask, SIGALRM);
  sigaddset(&newMask, SIGUSR1);
  HANDLE_ERR(pthread_sigmask(SIG_BLOCK, &newMask, &oldMask));
  atomic_int flag = 0;
  srand(time(NULL));
  struct shop shop;
  shop.n = number_of_products;
  for (int i = 0; i < number_of_products; i++) {
    shop.products[i] = i + 1;
    int code = pthread_mutex_init(&shop.mutexes[i], NULL);
    if (code != 0) {
      ERR("Mutex");
    }
  }
  shuffle(shop.products, shop.n);

  struct worker workers[MAXWORKERS];

  workers[MAXWORKERS - 1].worker_id = MAXWORKERS;
  workers[MAXWORKERS - 1].shop = &shop;
  workers[MAXWORKERS - 1].seed = rand();
  workers[MAXWORKERS - 1].flag = &flag;
  workers[MAXWORKERS - 1].mask = &newMask;
  HANDLE_ERR(pthread_create(&workers[MAXWORKERS - 1].thread_pid, NULL,
                            sig_handler, (void*)&workers[MAXWORKERS - 1]));

  for (int i = 0; i < number_of_workers; i++) {
    workers[i].worker_id = i;
    workers[i].shop = &shop;
    workers[i].seed = rand();
    workers[i].flag = &flag;
    HANDLE_ERR(pthread_create(&(workers[i].thread_pid), NULL, worker,
                              (void*)&workers[i]));
  }

  for (int i = 0; i < number_of_workers; i++) {
    HANDLE_ERR(pthread_join(workers[i].thread_pid, NULL));
  }

  HANDLE_ERR(pthread_join(workers[MAXWORKERS - 1].thread_pid, NULL));
  for (int i = 0; i < number_of_products; i++) {
    HANDLE_ERR(pthread_mutex_destroy(&shop.mutexes[i]));
  }

  HANDLE_ERR(pthread_sigmask(SIG_UNBLOCK, &newMask, &oldMask));

  return 0;
}
