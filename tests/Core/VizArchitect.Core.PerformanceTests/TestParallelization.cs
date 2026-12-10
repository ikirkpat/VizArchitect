// Timing tests measure how long one action takes on this machine, so they run one at a time: a test
// running beside another would share the CPU and disk and read as slower than it is.
[assembly: CollectionBehavior(DisableTestParallelization = true)]
