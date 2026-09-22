using System.Runtime.CompilerServices;

// 테스트 어셈블리가 internal 을 볼 수 있게 한다 (-491).
// BuildPlaceholderName 은 internal 이라 IVT 없이는 GetOut.Network.Tests 에서 못 부른다.
[assembly: InternalsVisibleTo("GetOut.Network.Tests")]
