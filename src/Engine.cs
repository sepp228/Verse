using System;
using System.Linq;
using System.Diagnostics;
using Windows.AI.MachineLearning;
using System.Runtime.InteropServices;
[ComImport,Guid("c71e953f-37b4-4564-8658-d8396866db0d"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IThreadOptions { void SetIntraOpNumThreadsOverride(uint count); }
class Engine : IDisposable {
    LearningModel graph;
    LearningModelSession session;
    LearningModelBinding binding;
    public Engine(string path){
        graph=LearningModel.LoadFromFilePath(path);
        var options=new LearningModelSessionOptions();((IThreadOptions)(object)options).SetIntraOpNumThreadsOverride(1);session=new LearningModelSession(graph,new LearningModelDevice(LearningModelDeviceKind.Cpu),options);
        binding=new LearningModelBinding(session);
    }
    public float[] Predict(float[] data){
        binding.Bind("waveform",TensorFloat.CreateFromArray(new long[]{data.Length},data));
        var result=session.Evaluate(binding,"");
        var tensor=(TensorFloat)result.Outputs["output_0"];
        var values=tensor.GetAsVectorView().ToArray();
        binding.Clear();return values;
    }
    public void Dispose(){if(session!=null)session.Dispose();if(graph!=null)graph.Dispose();}
}
