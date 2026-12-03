using System;
using System.Runtime.InteropServices;
using UnityEngine;

/// <summary>
/// Desktop window helpers: Esc exits fullscreen and minimizes the game window.
/// </summary>
public class WindowControls : MonoBehaviour
{
    static WindowControls _instance;

    void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(this);
            return;
        }
        _instance = this;

        // Guarantee windowed startup even if a previous player prefs forced fullscreen.
        if (Screen.fullScreen)
            Screen.fullScreenMode = FullScreenMode.Windowed;
    }

    void OnDestroy()
    {
        if (_instance == this)
            _instance = null;
    }

    void Update()
    {
        if (!Input.GetKeyDown(KeyCode.Escape))
            return;

        if (Screen.fullScreen || Screen.fullScreenMode != FullScreenMode.Windowed)
        {
            Screen.fullScreenMode = FullScreenMode.Windowed;
            MinimizeWindow();
        }
    }

    static void MinimizeWindow()
    {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        IntPtr hwnd = GetActiveWindow();
        if (hwnd != IntPtr.Zero)
            ShowWindow(hwnd, 6); // SW_MINIMIZE
#elif UNITY_STANDALONE_OSX && !UNITY_EDITOR
        MiniaturizeMacWindow();
#endif
    }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
    [DllImport("user32.dll")]
    static extern IntPtr GetActiveWindow();

    [DllImport("user32.dll")]
    static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
#endif

#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
    static void MiniaturizeMacWindow()
    {
        try
        {
            IntPtr nsAppClass = objc_getClass("NSApplication");
            IntPtr sharedAppSel = sel_registerName("sharedApplication");
            IntPtr app = objc_msgSend_retIntPtr(nsAppClass, sharedAppSel);
            if (app == IntPtr.Zero)
                return;

            IntPtr mainWindowSel = sel_registerName("mainWindow");
            IntPtr window = objc_msgSend_retIntPtr(app, mainWindowSel);
            if (window == IntPtr.Zero)
                return;

            IntPtr miniaturizeSel = sel_registerName("miniaturize:");
            objc_msgSend_void_IntPtr(window, miniaturizeSel, IntPtr.Zero);
        }
        catch (Exception e)
        {
            Debug.LogWarning("[WindowControls] Failed to minimize macOS window: " + e.Message);
        }
    }

    [DllImport("/usr/lib/libobjc.dylib")]
    static extern IntPtr objc_getClass(string name);

    [DllImport("/usr/lib/libobjc.dylib")]
    static extern IntPtr sel_registerName(string name);

    [DllImport("/usr/lib/libobjc.dylib", EntryPoint = "objc_msgSend")]
    static extern IntPtr objc_msgSend_retIntPtr(IntPtr receiver, IntPtr selector);

    [DllImport("/usr/lib/libobjc.dylib", EntryPoint = "objc_msgSend")]
    static extern void objc_msgSend_void_IntPtr(IntPtr receiver, IntPtr selector, IntPtr arg);
#endif
}
