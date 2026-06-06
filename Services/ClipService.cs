using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;

namespace CatsCoffee.Services;

public class ClipService
{
    private readonly InferenceSession _session;

    public ClipService()
    {
        var modelPath = Path.Combine(
            AppContext.BaseDirectory,
            "MLModels",
            "clip-vit-base-patch32",
            "model.onnx");

        _session = new InferenceSession(modelPath);
    }

    public object Test()
    {
        return new
        {
            Inputs = _session.InputMetadata.Keys,
            Outputs = _session.OutputMetadata.Keys
        };
    }

    public float[] GetImageEmbedding(Stream imageStream)
    {
        var pixelValues = PreprocessImage(imageStream);

        // Для CLIP нужны ещё текстовые входы, даже если нам нужен только image_embeds.
        var inputIds = new DenseTensor<long>(new[] { 1, 77 });
        var attentionMask = new DenseTensor<long>(new[] { 1, 77 });

        for (int i = 0; i < 77; i++)
        {
            inputIds[0, i] = 0;
            attentionMask[0, i] = 0;
        }

        var inputs = new List<NamedOnnxValue>
        {
            NamedOnnxValue.CreateFromTensor("input_ids", inputIds),
            NamedOnnxValue.CreateFromTensor("pixel_values", pixelValues),
            NamedOnnxValue.CreateFromTensor("attention_mask", attentionMask)
        };

        using var results = _session.Run(inputs);

        var imageEmbeds = results
            .First(x => x.Name == "image_embeds")
            .AsTensor<float>()
            .ToArray();

        return NormalizeVector(imageEmbeds);
    }

    private static DenseTensor<float> PreprocessImage(Stream imageStream)
    {
        using var image = Image.Load<Rgb24>(imageStream);

        image.Mutate(x =>
        {
            x.Resize(new ResizeOptions
            {
                Size = new Size(224, 224),
                Mode = ResizeMode.Crop
            });
        });

        var tensor = new DenseTensor<float>(new[] { 1, 3, 224, 224 });

        float[] mean = { 0.48145466f, 0.4578275f, 0.40821073f };
        float[] std = { 0.26862954f, 0.26130258f, 0.27577711f };

        for (int y = 0; y < 224; y++)
        {
            for (int x = 0; x < 224; x++)
            {
                var pixel = image[x, y];

                var r = pixel.R / 255f;
                var g = pixel.G / 255f;
                var b = pixel.B / 255f;

                tensor[0, 0, y, x] = (r - mean[0]) / std[0];
                tensor[0, 1, y, x] = (g - mean[1]) / std[1];
                tensor[0, 2, y, x] = (b - mean[2]) / std[2];
            }
        }

        return tensor;
    }

    private static float[] NormalizeVector(float[] vector)
    {
        var norm = Math.Sqrt(vector.Sum(x => x * x));

        if (norm == 0)
            return vector;

        for (int i = 0; i < vector.Length; i++)
            vector[i] = (float)(vector[i] / norm);

        return vector;
    }

    public static float CosineSimilarity(float[] a, float[] b)
    {
        if (a.Length != b.Length)
            return 0;

        float dot = 0;

        for (int i = 0; i < a.Length; i++)
            dot += a[i] * b[i];

        return dot;
    }
}