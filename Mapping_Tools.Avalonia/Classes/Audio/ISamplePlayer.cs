using System.Threading.Tasks;
using Mapping_Tools.Classes.HitsoundStuff;

namespace Mapping_Tools.Classes.Audio {
    public interface ISamplePlayer {
        Task PlayAsync(SampleGeneratingArgs args);

        void Stop();
    }
}
