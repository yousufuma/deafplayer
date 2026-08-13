using System.Collections;
using Mediapipe.Tasks.Vision.FaceDetector;
using UnityEngine;
using UnityEngine.Rendering;
using FaceDetectionResult = Mediapipe.Tasks.Components.Containers.DetectionResult;

namespace Mediapipe.Unity.Sample.FaceDetection
{
  public class MyFaceDetectorRunner : VisionTaskApiRunner<FaceDetector>
  {
    // 改成可选：不需要画红框
    [SerializeField] private DetectionResultAnnotationController _detectionResultAnnotationController;

    // 这是唯一的输出：你的 FaceToPosition 脚本只需要读这个
    public FaceDetectionResult CurrentResult;

    private Experimental.TextureFramePool _textureFramePool;

    // 这一行保留，用于配置模型路径
    public readonly FaceDetectionConfig config = new FaceDetectionConfig();

    public override void Stop()
    {
      base.Stop();
      _textureFramePool?.Dispose();
      _textureFramePool = null;
    }

    protected override IEnumerator Run()
    {
      // 1. 加载模型
      yield return AssetLoader.PrepareAssetAsync(config.ModelPath);

      // 2. 创建检测器
      var options = config.GetFaceDetectorOptions(config.RunningMode == Tasks.Vision.Core.RunningMode.LIVE_STREAM ? OnFaceDetectionsOutput : null);
      taskApi = FaceDetector.CreateFromOptions(options, GpuManager.GpuResources);
      
      // 3. 启动摄像头
      var imageSource = ImageSourceProvider.ImageSource;
      yield return imageSource.Play();

      if (!imageSource.isPrepared)
      {
        Debug.LogError("Failed to start ImageSource, exiting...");
        yield break;
      }

      // 4. 初始化纹理池
      _textureFramePool = new Experimental.TextureFramePool(imageSource.textureWidth, imageSource.textureHeight, TextureFormat.RGBA32, 10);

      // 【关键修改 1】如果不拖 Screen，这里就直接跳过，不报错
      if (screen != null)
      {
          screen.Initialize(imageSource);
      }

      // 【关键修改 2】如果不拖 Controller，这里也跳过
      if (_detectionResultAnnotationController != null)
      {
          SetupAnnotationController(_detectionResultAnnotationController, imageSource);
      }

      var transformationOptions = imageSource.GetTransformationOptions();
      var flipHorizontally = transformationOptions.flipHorizontally;
      var flipVertically = transformationOptions.flipVertically;
      var imageProcessingOptions = new Tasks.Vision.Core.ImageProcessingOptions(rotationDegrees: (int)transformationOptions.rotationAngle);

      AsyncGPUReadbackRequest req = default;
      var waitUntilReqDone = new WaitUntil(() => req.done);
      var waitForEndOfFrame = new WaitForEndOfFrame();
      var result = FaceDetectionResult.Alloc(options.numFaces);

      // 检查 GPU 支持
      var canUseGpuImage = SystemInfo.graphicsDeviceType == GraphicsDeviceType.OpenGLES3 && GpuManager.GpuResources != null;
      using var glContext = canUseGpuImage ? GpuManager.GetGlContext() : null;

      while (true)
      {
        if (isPaused) yield return new WaitWhile(() => isPaused);

        if (!_textureFramePool.TryGetTextureFrame(out var textureFrame))
        {
          yield return null;
          continue;
        }

        // 读取图片数据
        Image image;
        if (config.ImageReadMode == ImageReadMode.CPU)
        {
            yield return waitForEndOfFrame;
            textureFrame.ReadTextureOnCPU(imageSource.GetCurrentTexture(), flipHorizontally, flipVertically);
            image = textureFrame.BuildCPUImage();
            textureFrame.Release();
        }
        else 
        {
            req = textureFrame.ReadTextureAsync(imageSource.GetCurrentTexture(), flipHorizontally, flipVertically);
            yield return waitUntilReqDone;
            if (req.hasError) continue;
            image = textureFrame.BuildCPUImage();
            textureFrame.Release();
        }

        // --- 核心识别循环 ---
        switch (taskApi.runningMode)
        {
          case Tasks.Vision.Core.RunningMode.IMAGE:
            if (taskApi.TryDetect(image, imageProcessingOptions, ref result))
            {
              // 存数据
              CurrentResult = result;
              // 如果有画图工具才画，没有就不画
              if (_detectionResultAnnotationController != null) _detectionResultAnnotationController.DrawNow(result);
            }
            else
            {
              CurrentResult = default;
              if (_detectionResultAnnotationController != null) _detectionResultAnnotationController.DrawNow(default);
            }
            break;
          case Tasks.Vision.Core.RunningMode.VIDEO:
            if (taskApi.TryDetectForVideo(image, GetCurrentTimestampMillisec(), imageProcessingOptions, ref result))
            {
              CurrentResult = result;
              if (_detectionResultAnnotationController != null) _detectionResultAnnotationController.DrawNow(result);
            }
            else
            {
              CurrentResult = default;
              if (_detectionResultAnnotationController != null) _detectionResultAnnotationController.DrawNow(default);
            }
            break;
          case Tasks.Vision.Core.RunningMode.LIVE_STREAM:
            taskApi.DetectAsync(image, GetCurrentTimestampMillisec(), imageProcessingOptions);
            break;
        }
      }
    }

    private void OnFaceDetectionsOutput(FaceDetectionResult result, Image image, long timestamp)
    {
      // 异步模式也要存数据
      CurrentResult = result;
      if (_detectionResultAnnotationController != null)
      {
          _detectionResultAnnotationController.DrawLater(result);
      }
    }
  }
}