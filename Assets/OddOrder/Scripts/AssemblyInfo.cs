using System.Runtime.CompilerServices;

// Lets the editor tools and the automated tests drive order state directly.
[assembly: InternalsVisibleTo("OddOrder.Editor")]
[assembly: InternalsVisibleTo("OddOrder.Tests.EditMode")]
[assembly: InternalsVisibleTo("OddOrder.Tests.PlayMode")]
