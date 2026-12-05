// NamedShortcutMenu.dll
//
// Windows 11 main right-click menu entry "Create desktop shortcut".
// Windows 11 only shows packaged IExplorerCommand handlers in its main menu;
// this DLL is that handler. The sparse package (msix/AppxManifest.xml) registers
// it for every file type ("*") and for folders ("Directory").
//
// Invoke() simply starts NamedShortcut.exe (beside this DLL) with the selected
// paths, so all naming and shortcut logic stays in one place.
//
// Builds with MinGW-w64 (CI) or MSVC. No WRL/ATL dependency.

#include <windows.h>
#include <shlobj.h>
#include <shobjidl.h>
#include <shlwapi.h>
#include <new>
#include <string>
#include <cstdarg>
#include <cstdio>

// {FA22340A-E2FB-4464-A75F-76E767A8913E}  -- must match msix/AppxManifest.xml
static const CLSID CLSID_CreateShortcutCommand =
    {0xfa22340a, 0xe2fb, 0x4464, {0xa7, 0x5f, 0x76, 0xe7, 0x67, 0xa8, 0x91, 0x3e}};

static HMODULE g_module = nullptr;
static LONG g_objects = 0;
static LONG g_locks = 0;

static std::wstring ModuleDir()
{
    wchar_t path[MAX_PATH * 2];
    DWORD n = GetModuleFileNameW(g_module, path, ARRAYSIZE(path));
    if (n == 0 || n >= ARRAYSIZE(path)) return L"";
    std::wstring s(path, n);
    size_t slash = s.find_last_of(L"\\/");
    return slash == std::wstring::npos ? L"" : s.substr(0, slash);
}

static std::wstring ExePath() { return ModuleDir() + L"\\NamedShortcut.exe"; }

// Small log of what Explorer asks, for troubleshooting:
// %LOCALAPPDATA%\NamedShortcut\menu-log.txt (kept under 256 KB).
static void Log(const wchar_t* fmt, ...)
{
    wchar_t dir[MAX_PATH];
    DWORD n = GetEnvironmentVariableW(L"LOCALAPPDATA", dir, MAX_PATH);
    if (n == 0 || n >= MAX_PATH) return;
    std::wstring folder = std::wstring(dir) + L"\\NamedShortcut";
    CreateDirectoryW(folder.c_str(), nullptr);
    std::wstring file = folder + L"\\menu-log.txt";

    WIN32_FILE_ATTRIBUTE_DATA fad;
    if (GetFileAttributesExW(file.c_str(), GetFileExInfoStandard, &fad) && fad.nFileSizeLow > 256 * 1024)
        DeleteFileW(file.c_str());

    wchar_t msg[1024];
    va_list args;
    va_start(args, fmt);
    _vsnwprintf(msg, ARRAYSIZE(msg) - 1, fmt, args);
    va_end(args);
    msg[ARRAYSIZE(msg) - 1] = 0;

    SYSTEMTIME t;
    GetLocalTime(&t);
    char line[1400];
    int len = snprintf(line, sizeof(line), "%04d-%02d-%02d %02d:%02d:%02d.%03d pid %lu  ",
                       t.wYear, t.wMonth, t.wDay, t.wHour, t.wMinute, t.wSecond, t.wMilliseconds,
                       GetCurrentProcessId());
    len += WideCharToMultiByte(CP_UTF8, 0, msg, -1, line + len, (int)sizeof(line) - len - 2, nullptr, nullptr) - 1;
    if (len < 0) return;
    line[len++] = '\r';
    line[len++] = '\n';

    HANDLE h = CreateFileW(file.c_str(), FILE_APPEND_DATA, FILE_SHARE_READ | FILE_SHARE_WRITE, nullptr,
                           OPEN_ALWAYS, FILE_ATTRIBUTE_NORMAL, nullptr);
    if (h == INVALID_HANDLE_VALUE) return;
    DWORD written;
    WriteFile(h, line, (DWORD)len, &written, nullptr);
    CloseHandle(h);
}

// Quote one argument the way CommandLineToArgvW / the CRT parse it.
static void AppendQuoted(std::wstring& cmd, const std::wstring& arg)
{
    cmd += L" \"";
    size_t backslashes = 0;
    for (wchar_t c : arg)
    {
        if (c == L'\\') { backslashes++; continue; }
        if (c == L'"') { cmd.append(backslashes * 2 + 1, L'\\'); cmd += L'"'; }
        else { cmd.append(backslashes, L'\\'); cmd += c; }
        backslashes = 0;
    }
    cmd.append(backslashes * 2, L'\\');
    cmd += L'"';
}

class CreateShortcutCommand final : public IExplorerCommand, public IObjectWithSite
{
    LONG m_ref = 1;
    IUnknown* m_site = nullptr;
public:
    CreateShortcutCommand() { InterlockedIncrement(&g_objects); Log(L"created"); }
    ~CreateShortcutCommand() { if (m_site) m_site->Release(); InterlockedDecrement(&g_objects); }

    // IUnknown
    IFACEMETHODIMP QueryInterface(REFIID riid, void** ppv) override
    {
        if (!ppv) return E_POINTER;
        if (riid == IID_IUnknown || riid == IID_IExplorerCommand)
            *ppv = static_cast<IExplorerCommand*>(this);
        else if (riid == IID_IObjectWithSite)
            *ppv = static_cast<IObjectWithSite*>(this);
        else
        {
            *ppv = nullptr;
            return E_NOINTERFACE;
        }
        AddRef();
        return S_OK;
    }
    IFACEMETHODIMP_(ULONG) AddRef() override { return InterlockedIncrement(&m_ref); }
    IFACEMETHODIMP_(ULONG) Release() override
    {
        LONG r = InterlockedDecrement(&m_ref);
        if (r == 0) delete this;
        return r;
    }

    // IExplorerCommand
    IFACEMETHODIMP GetTitle(IShellItemArray*, LPWSTR* name) override
    {
        Log(L"GetTitle");
        return SHStrDupW(L"Create desktop shortcut", name);
    }
    IFACEMETHODIMP GetIcon(IShellItemArray*, LPWSTR* icon) override
    {
        std::wstring s = ExePath() + L",0";
        return SHStrDupW(s.c_str(), icon);
    }
    IFACEMETHODIMP GetToolTip(IShellItemArray*, LPWSTR* tip) override
    {
        *tip = nullptr;
        return E_NOTIMPL;
    }
    IFACEMETHODIMP GetCanonicalName(GUID* guid) override
    {
        *guid = CLSID_CreateShortcutCommand;
        return S_OK;
    }
    IFACEMETHODIMP GetState(IShellItemArray* items, BOOL okToBeSlow, EXPCMDSTATE* state) override
    {
        // Always shown: Explorer may ask before it hands over the selection, and
        // anything that isn't a real file or folder is skipped in Invoke.
        DWORD count = 0;
        if (items) items->GetCount(&count);
        Log(L"GetState items=%lu slow=%d", count, okToBeSlow);
        *state = ECS_ENABLED;
        return S_OK;
    }

    // IObjectWithSite (Explorer hands the command its site; kept for completeness)
    IFACEMETHODIMP SetSite(IUnknown* site) override
    {
        if (m_site) m_site->Release();
        m_site = site;
        if (m_site) m_site->AddRef();
        return S_OK;
    }
    IFACEMETHODIMP GetSite(REFIID riid, void** ppv) override
    {
        if (!ppv) return E_POINTER;
        *ppv = nullptr;
        return m_site ? m_site->QueryInterface(riid, ppv) : E_FAIL;
    }
    IFACEMETHODIMP Invoke(IShellItemArray* items, IBindCtx*) override
    {
        if (!items) return E_INVALIDARG;
        DWORD count = 0;
        HRESULT hr = items->GetCount(&count);
        Log(L"Invoke items=%lu hr=0x%08lx", count, (unsigned long)hr);
        if (FAILED(hr)) return hr;

        std::wstring exe = ExePath();
        std::wstring cmd = L"\"" + exe + L"\"";
        for (DWORD i = 0; i < count; i++)
        {
            IShellItem* item = nullptr;
            if (FAILED(items->GetItemAt(i, &item))) continue;
            LPWSTR path = nullptr;
            if (SUCCEEDED(item->GetDisplayName(SIGDN_FILESYSPATH, &path)) && path)
            {
                AppendQuoted(cmd, path);
                CoTaskMemFree(path);
            }
            item->Release();
        }

        STARTUPINFOW si = {};
        si.cb = sizeof(si);
        PROCESS_INFORMATION pi = {};
        std::wstring dir = ModuleDir();
        if (!CreateProcessW(exe.c_str(), &cmd[0], nullptr, nullptr, FALSE, 0, nullptr,
                            dir.empty() ? nullptr : dir.c_str(), &si, &pi))
        {
            DWORD err = GetLastError();
            Log(L"CreateProcess failed %lu for %ls", err, exe.c_str());
            return HRESULT_FROM_WIN32(err);
        }
        CloseHandle(pi.hThread);
        CloseHandle(pi.hProcess);
        return S_OK;
    }
    IFACEMETHODIMP GetFlags(EXPCMDFLAGS* flags) override
    {
        *flags = ECF_DEFAULT;
        return S_OK;
    }
    IFACEMETHODIMP EnumSubCommands(IEnumExplorerCommand** e) override
    {
        *e = nullptr;
        return E_NOTIMPL;
    }
};

class ClassFactory final : public IClassFactory
{
public:
    IFACEMETHODIMP QueryInterface(REFIID riid, void** ppv) override
    {
        if (!ppv) return E_POINTER;
        if (riid == IID_IUnknown || riid == IID_IClassFactory)
        {
            *ppv = static_cast<IClassFactory*>(this);
            AddRef();
            return S_OK;
        }
        *ppv = nullptr;
        return E_NOINTERFACE;
    }
    IFACEMETHODIMP_(ULONG) AddRef() override { return 2; }   // static instance
    IFACEMETHODIMP_(ULONG) Release() override { return 1; }

    IFACEMETHODIMP CreateInstance(IUnknown* outer, REFIID riid, void** ppv) override
    {
        if (!ppv) return E_POINTER;
        *ppv = nullptr;
        if (outer) return CLASS_E_NOAGGREGATION;
        auto* cmd = new (std::nothrow) CreateShortcutCommand();
        if (!cmd) return E_OUTOFMEMORY;
        HRESULT hr = cmd->QueryInterface(riid, ppv);
        cmd->Release();
        return hr;
    }
    IFACEMETHODIMP LockServer(BOOL lock) override
    {
        if (lock) InterlockedIncrement(&g_locks); else InterlockedDecrement(&g_locks);
        return S_OK;
    }
};

static ClassFactory g_factory;

extern "C" BOOL WINAPI DllMain(HINSTANCE instance, DWORD reason, LPVOID)
{
    if (reason == DLL_PROCESS_ATTACH)
    {
        g_module = instance;
        DisableThreadLibraryCalls(instance);
    }
    return TRUE;
}

extern "C" HRESULT __stdcall DllGetClassObject(REFCLSID clsid, REFIID riid, void** ppv)
{
    if (!ppv) return E_POINTER;
    *ppv = nullptr;
    if (clsid != CLSID_CreateShortcutCommand) return CLASS_E_CLASSNOTAVAILABLE;
    Log(L"DllGetClassObject");
    return g_factory.QueryInterface(riid, ppv);
}

extern "C" HRESULT __stdcall DllCanUnloadNow()
{
    return (g_objects == 0 && g_locks == 0) ? S_OK : S_FALSE;
}
