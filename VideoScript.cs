using UnityEngine;
using System.Diagnostics;
using System.IO;
using System.Threading;
using UnityEngine.UI;

public class VideoScript : MonoBehaviour
{
    public string ffmpegPath = @"C:\ffmpeg\bin\ffmpeg.exe";
    public string streamURL = ""; 
    
    public int width = 1920;
    public int height = 1080;
    //public RawImage targetImage;
    public Renderer videoRenderer;


    private Texture2D texture;

    private Thread thread;
    private Process ffmpeg;

    private byte[] buffer1;
    private byte[] buffer2;
    private byte[] activeBuffer;
    private byte[] displayBuffer;

    private bool frameReady = false;
    private object lockObj = new object();
    private bool isRunning = true;

    void Awake()
    {
        Application.runInBackground = true;
    }
    void Start()
    {
        texture = new Texture2D(width, height, TextureFormat.RGB24, false);
        //targetImage.texture = texture;
        videoRenderer.material.mainTexture = texture;

        // RawImage'ı ekran boyutuna göre ayarla
        //RectTransform rt = targetImage.GetComponent<RectTransform>();
        //rt.anchorMin = new Vector2(0, 0);
        //rt.anchorMax = new Vector2(1, 1);
        //rt.offsetMin = Vector2.zero;
        //rt.offsetMax = Vector2.zero;

        int frameSize = width * height * 3;
        buffer1 = new byte[frameSize];
        buffer2 = new byte[frameSize];
        activeBuffer = buffer1;
        displayBuffer = buffer2;

        thread = new Thread(ReadStream);
        thread.IsBackground = true;
        thread.Start();
    }

    void ReadStream()
    {
        ProcessStartInfo psi = new ProcessStartInfo
        {
            FileName = ffmpegPath,
            Arguments = $"-re -fflags nobuffer -flags low_delay -i \"{streamURL}\" -vf \"scale={width}:{height},fps=24,vflip\" -f rawvideo -pix_fmt rgb24 -",
            RedirectStandardOutput = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        ffmpeg = Process.Start(psi);
        Stream output = ffmpeg.StandardOutput.BaseStream;

        int frameSize = width * height * 3;

        while (isRunning)
        {
            int read = 0;
            while (read < frameSize)
            {
                int bytes = output.Read(activeBuffer, read, frameSize - read);
                if (bytes == 0)
                {
                    isRunning = false;
                    break;
                }
                read += bytes;
            }

            lock (lockObj)
            {
                var temp = activeBuffer;
                activeBuffer = displayBuffer;
                displayBuffer = temp;
                frameReady = true;
            }
        }
    }

    void Update()
    {
        bool shouldUpdate = false;
        lock (lockObj)
        {
            if (frameReady)
            {
                shouldUpdate = true;
                frameReady = false;
            }
        }

        if (shouldUpdate)
        {
            texture.LoadRawTextureData(displayBuffer);
            texture.Apply();
        }
    }

    void OnDestroy()
    {
        isRunning = false;

        if (ffmpeg != null && !ffmpeg.HasExited)
            ffmpeg.Kill();

        if (thread != null && thread.IsAlive)
            thread.Join();
    }
}
