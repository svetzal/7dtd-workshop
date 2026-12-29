// Run the integration executable in the exact Mono runtime bundled with the Mac game.
#include <dlfcn.h>
#include <stdio.h>
#include <stdlib.h>

// InControl reads Unity time to schedule key repeats.
static float input_time(void) { return 1.0f; }

// Outside Unity, the game still asks for a profiler marker when it clones items.
static void *marker(void *name, unsigned short category, unsigned short flags, int count) { return NULL; }
int main(int argc, char **argv) {
    if (argc < 5) return 2;
    void *lib = dlopen(argv[1], RTLD_NOW | RTLD_GLOBAL);
    if (!lib) { fprintf(stderr, "%s\n", dlerror()); return 2; }
    void (*path)(const char *) = dlsym(lib, "mono_set_assemblies_path");
    void *(*init)(const char *, const char *) = dlsym(lib, "mono_jit_init_version");
    void *(*openAssembly)(void *, const char *) = dlsym(lib, "mono_domain_assembly_open");
    int (*run)(void *, void *, int, char **) = dlsym(lib, "mono_jit_exec");
    void (*map)(void *, const char *, const char *, const char *, const char *) = dlsym(lib, "mono_dllmap_insert");
    if (!map || !path || !init || !openAssembly || !run) return 2;
    path(argv[2]);
    void *domain = init("WorkshopTests", "v4.0.30319");
    if (!domain) return 2;
    map(NULL, "System.Native", NULL, argv[3], NULL);
    void (*add)(const char *, const void *) = dlsym(lib, "mono_add_internal_call");
    if (!add) return 2;
    add("UnityEngine.Time::get_realtimeSinceStartup", input_time);
    add("Unity.Profiling.LowLevel.Unsafe.ProfilerUnsafeUtility::CreateMarker", marker);
    void *assembly = openAssembly(domain, argv[4]);
    if (!assembly) return 2;
    return run(domain, assembly, argc - 4, argv + 4);
}
