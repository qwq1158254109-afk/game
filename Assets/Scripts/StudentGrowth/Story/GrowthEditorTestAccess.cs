#if UNITY_EDITOR
using System.Runtime.CompilerServices;
// Give automated Unity test assemblies access without widening the player/runtime API.
[assembly: InternalsVisibleTo("StudentGrowth.EditMode.Tests")]
[assembly: InternalsVisibleTo("StudentGrowth.PlayMode.Tests")]
#endif
