using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;

namespace EspKeyboardStudio
{
    public sealed class LampPosition
    {
        public int Index;
        public double X;
        public double Y;
        public double Z;
        public double XNorm;
        public double YNorm;
    }

    /// <summary>
    /// 通过 Windows 官方 Windows.Devices.Lights.LampArray（后台环境光）接口控制键盘。
    /// 不直接打开 HID，不接管 HID，不会和 Windows 动态灯光争抢设备；
    /// 是否实际获得控制权由 Windows 根据用户在“动态灯光”设置中的前后台应用优先级决定。
    ///
    /// 为了兼容没有 Windows SDK / C#/WinRT 的环境，这里用反射调用 WinRT API。
    /// </summary>
    public sealed class WinRtLampArray : IDisposable
    {
        private static readonly object InitLock = new object();
        private static bool _initialized;
        private static string _initError;

        private static Type _lampArrayType;
        private static Type _deviceInformationType;
        private static Type _colorType;
        private static MethodInfo _getSelectorMethod;
        private static MethodInfo _findAllAsyncMethod;
        private static MethodInfo _fromIdAsyncMethod;
        private static MethodInfo _asTaskMethod;
        private static MethodInfo _getLampInfoMethod;
        private static MethodInfo _setColorsForIndicesMethod;
        private static MethodInfo _setColorForIndexMethod;
        private static PropertyInfo _isAvailableProperty;
        private static PropertyInfo _lampCountProperty;
        private static PropertyInfo _lampArrayKindProperty;
        private static PropertyInfo _minUpdateIntervalProperty;
        private static PropertyInfo _deviceIdProperty;
        private static PropertyInfo _deviceNameProperty;
        private static PropertyInfo _positionProperty;
        private static FieldInfo _positionXField;
        private static FieldInfo _positionYField;
        private static FieldInfo _positionZField;
        private static FieldInfo _colorAField;
        private static FieldInfo _colorRField;
        private static FieldInfo _colorGField;
        private static FieldInfo _colorBField;
        private static PropertyInfo _colorAProperty;
        private static PropertyInfo _colorRProperty;
        private static PropertyInfo _colorGProperty;
        private static PropertyInfo _colorBProperty;

        private readonly object _sync = new object();
        private object _lampArray;
        private Array _colorArray;
        private int[] _lampIndexes;
        private object _boxedColor;
        private int _lampCount;
        private bool _available;
        private bool _connected;
        private bool _disposed;
        private string _deviceId;
        private string _deviceName;
        private uint _lampArrayKind;
        private double _minUpdateIntervalMs;
        private string _lastError;
        private readonly List<LampPosition> _positions = new List<LampPosition>();

        public bool IsConnected { get { return _connected; } }
        public bool IsAvailable { get { return _available; } }
        public int LampCount { get { return _lampCount; } }
        public string DeviceId { get { return _deviceId; } }
        public string DeviceName { get { return _deviceName; } }
        public uint LampArrayKind { get { return _lampArrayKind; } }
        public double MinUpdateIntervalMs { get { return _minUpdateIntervalMs; } }
        public string LastError { get { return _lastError; } }
        public IList<LampPosition> Positions { get { return _positions; } }
        public static string InitializationError { get { return _initError; } }

        public static bool IsRuntimeSupported
        {
            get
            {
                EnsureInitialized();
                return _initialized;
            }
        }

        private static void EnsureInitialized()
        {
            if (_initialized) return;
            lock (InitLock)
            {
                if (_initialized) return;
                try
                {
                    InitializeReflection();
                    _initialized = true;
                }
                catch (Exception ex)
                {
                    _initError = UnwrapMessage(ex);
                    _initialized = false;
                }
            }
        }

        private static void InitializeReflection()
        {
            _lampArrayType = Type.GetType("Windows.Devices.Lights.LampArray, Windows.Devices.Lights, ContentType=WindowsRuntime", false);
            _deviceInformationType = Type.GetType("Windows.Devices.Enumeration.DeviceInformation, Windows.Devices.Enumeration, ContentType=WindowsRuntime", false);

            if (_lampArrayType == null)
                throw new InvalidOperationException("当前 Windows 版本没有 Windows.Devices.Lights.LampArray 环境光接口");
            if (_deviceInformationType == null)
                throw new InvalidOperationException("当前 Windows 版本没有 DeviceInformation 接口");

            _getSelectorMethod = _lampArrayType.GetMethod("GetDeviceSelector", BindingFlags.Public | BindingFlags.Static, null, Type.EmptyTypes, null);
            if (_getSelectorMethod == null)
                throw new InvalidOperationException("找不到 LampArray.GetDeviceSelector");

            _findAllAsyncMethod = _deviceInformationType.GetMethod("FindAllAsync", BindingFlags.Public | BindingFlags.Static, null, new Type[] { typeof(string) }, null);
            if (_findAllAsyncMethod == null)
                throw new InvalidOperationException("找不到 DeviceInformation.FindAllAsync(string)");

            _fromIdAsyncMethod = _lampArrayType.GetMethod("FromIdAsync", BindingFlags.Public | BindingFlags.Static, null, new Type[] { typeof(string) }, null);
            if (_fromIdAsyncMethod == null)
                throw new InvalidOperationException("找不到 LampArray.FromIdAsync(string)");

            _getLampInfoMethod = _lampArrayType.GetMethod("GetLampInfo", BindingFlags.Public | BindingFlags.Instance, null, new Type[] { typeof(int) }, null);
            if (_getLampInfoMethod == null)
                throw new InvalidOperationException("找不到 LampArray.GetLampInfo(int)");

            _isAvailableProperty = _lampArrayType.GetProperty("IsAvailable");
            _lampCountProperty = _lampArrayType.GetProperty("LampCount");
            _lampArrayKindProperty = _lampArrayType.GetProperty("LampArrayKind");
            _minUpdateIntervalProperty = _lampArrayType.GetProperty("MinUpdateInterval");
            _deviceIdProperty = _deviceInformationType.GetProperty("Id");
            _deviceNameProperty = _deviceInformationType.GetProperty("Name");

            if (_isAvailableProperty == null || _lampCountProperty == null)
                throw new InvalidOperationException("LampArray 缺少 IsAvailable/LampCount 属性");

            Type lampInfoType = _getLampInfoMethod.ReturnType;
            _positionProperty = lampInfoType.GetProperty("Position");
            if (_positionProperty != null)
            {
                Type positionType = _positionProperty.PropertyType;
                _positionXField = positionType.GetField("X");
                _positionYField = positionType.GetField("Y");
                _positionZField = positionType.GetField("Z");
            }

            _colorAField = null;
            _colorRField = null;
            _colorGField = null;
            _colorBField = null;

            // 注意：WinRT 投影里方法签名中的 Windows.UI.Color 与通过 Type.GetType 解析出的
            // Color 可能属于不同的投影类型，所以这里从方法签名反推出它实际要求的 Color 类型。
            _setColorsForIndicesMethod = _lampArrayType.GetMethod("SetColorsForIndices", BindingFlags.Public | BindingFlags.Instance);
            _setColorForIndexMethod = _lampArrayType.GetMethod("SetColorForIndex", BindingFlags.Public | BindingFlags.Instance);

            if (_setColorsForIndicesMethod != null)
            {
                ParameterInfo[] ps = _setColorsForIndicesMethod.GetParameters();
                if (ps.Length > 0 && ps[0].ParameterType.IsArray)
                    _colorType = ps[0].ParameterType.GetElementType();
            }
            if (_colorType == null && _setColorForIndexMethod != null)
            {
                ParameterInfo[] ps = _setColorForIndexMethod.GetParameters();
                if (ps.Length >= 2)
                    _colorType = ps[1].ParameterType;
            }
            if (_colorType == null)
                throw new InvalidOperationException("LampArray 没有 SetColorsForIndices/SetColorForIndex，无法按灯珠设置颜色");

            _colorAField = _colorType.GetField("A");
            _colorRField = _colorType.GetField("R");
            _colorGField = _colorType.GetField("G");
            _colorBField = _colorType.GetField("B");
            _colorAProperty = _colorType.GetProperty("A");
            _colorRProperty = _colorType.GetProperty("R");
            _colorGProperty = _colorType.GetProperty("G");
            _colorBProperty = _colorType.GetProperty("B");
            bool okA = _colorAField != null || _colorAProperty != null;
            bool okR = _colorRField != null || _colorRProperty != null;
            bool okG = _colorGField != null || _colorGProperty != null;
            bool okB = _colorBField != null || _colorBProperty != null;
            if (!okA || !okR || !okG || !okB)
                throw new InvalidOperationException("找不到 Windows.UI.Color 的 A/R/G/B 成员");

            _asTaskMethod = FindAsTaskMethod();
        }

        private static MethodInfo FindAsTaskMethod()
        {
            Assembly asm;
            try
            {
                asm = Assembly.Load("System.Runtime.WindowsRuntime");
            }
            catch (FileNotFoundException)
            {
                string path = Path.Combine(Path.GetDirectoryName(typeof(object).Assembly.Location), "System.Runtime.WindowsRuntime.dll");
                asm = Assembly.LoadFrom(path);
            }

            Type ext = asm.GetType("System.WindowsRuntimeSystemExtensions", false);
            if (ext == null)
                throw new InvalidOperationException("找不到 System.WindowsRuntimeSystemExtensions");

            foreach (MethodInfo m in ext.GetMethods(BindingFlags.Public | BindingFlags.Static))
            {
                if (m.Name != "AsTask" || !m.IsGenericMethodDefinition)
                    continue;
                ParameterInfo[] ps = m.GetParameters();
                if (ps.Length != 1)
                    continue;
                Type p = ps[0].ParameterType;
                if (!p.IsGenericType || p.GetGenericTypeDefinition().FullName != "Windows.Foundation.IAsyncOperation`1")
                    continue;
                if (!m.ReturnType.IsGenericType || m.ReturnType.GetGenericTypeDefinition().FullName != "System.Threading.Tasks.Task`1")
                    continue;
                return m;
            }
            throw new InvalidOperationException("找不到 AsTask<T>(IAsyncOperation<T>)");
        }

        private object AwaitOperation(object asyncOp, Type resultType)
        {
            if (asyncOp == null)
                throw new InvalidOperationException("WinRT 异步操作返回空值");
            MethodInfo closed = _asTaskMethod.MakeGenericMethod(resultType);
            Task task = (Task)closed.Invoke(null, new object[] { asyncOp });
            if (!task.Wait(4000))
                throw new TimeoutException("等待 WinRT 异步操作超时");
            return task.GetType().GetProperty("Result").GetValue(task, null);
        }

        private object InvokeAsync(MethodInfo method, object target, object[] args)
        {
            object op = method.Invoke(target, args);
            Type resultType = method.ReturnType.GetGenericArguments()[0];
            return AwaitOperation(op, resultType);
        }

        /// <summary>
        /// 枚举系统中的 LampArray，连接 ESP-KeyBoard（VID 303A/PID 8000）。
        /// 不会写入任何灯光；连接后是否可控制由 Windows 的 IsAvailable 决定。
        /// </summary>
        public bool Connect()
        {
            lock (_sync)
            {
                if (_disposed)
                    throw new ObjectDisposedException("WinRtLampArray");
                if (!IsRuntimeSupported)
                {
                    _lastError = _initError ?? "Windows 环境光接口不可用";
                    return false;
                }

                try
                {
                    _lastError = null;
                    _connected = false;
                    _lampArray = null;

                    string selector = (string)_getSelectorMethod.Invoke(null, null);
                    object collection = InvokeAsync(_findAllAsyncMethod, null, new object[] { selector });

                    object selected = null;
                    string selectedId = null;
                    string selectedName = null;
                    IEnumerable enumerable = collection as IEnumerable;
                    if (enumerable == null)
                        throw new InvalidOperationException("设备集合不支持枚举");

                    foreach (object item in enumerable)
                    {
                        string id = (string)_deviceIdProperty.GetValue(item, null);
                        string name = _deviceNameProperty != null ? (string)_deviceNameProperty.GetValue(item, null) : string.Empty;
                        if (id != null && id.IndexOf("VID_303A&PID_8000", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            selected = item;
                            selectedId = id;
                            selectedName = name;
                            break;
                        }
                    }

                    if (selected == null)
                    {
                        _lastError = "未找到 ESP-KeyBoard LampArray（VID 303A/PID 8000）。请确认 USB 已连接，并在键盘上切到 Win11 灯效模式。";
                        return false;
                    }

                    _deviceId = selectedId;
                    _deviceName = selectedName;
                    _lampArray = InvokeAsync(_fromIdAsyncMethod, null, new object[] { selectedId });
                    if (_lampArray == null)
                    {
                        _lastError = "LampArray.FromIdAsync 返回空值";
                        return false;
                    }

                    _lampCount = Convert.ToInt32(_lampCountProperty.GetValue(_lampArray, null));
                    if (_lampCount <= 0)
                    {
                        _lastError = "设备返回了 0 个灯珠";
                        return false;
                    }

                    if (_lampArrayKindProperty != null)
                    {
                        try { _lampArrayKind = Convert.ToUInt32(_lampArrayKindProperty.GetValue(_lampArray, null)); }
                        catch { _lampArrayKind = 0; }
                    }

                    _minUpdateIntervalMs = 0;
                    if (_minUpdateIntervalProperty != null)
                    {
                        try
                        {
                            object interval = _minUpdateIntervalProperty.GetValue(_lampArray, null);
                            if (interval is TimeSpan)
                                _minUpdateIntervalMs = ((TimeSpan)interval).TotalMilliseconds;
                        }
                        catch { _minUpdateIntervalMs = 0; }
                    }

                    _positions.Clear();
                    for (int i = 0; i < _lampCount; i++)
                    {
                        LampPosition pos = new LampPosition();
                        pos.Index = i;
                        try
                        {
                            object lampInfo = _getLampInfoMethod.Invoke(_lampArray, new object[] { i });
                            if (_positionProperty != null)
                            {
                                object v = _positionProperty.GetValue(lampInfo, null);
                                if (_positionXField != null) pos.X = Convert.ToDouble(_positionXField.GetValue(v));
                                if (_positionYField != null) pos.Y = Convert.ToDouble(_positionYField.GetValue(v));
                                if (_positionZField != null) pos.Z = Convert.ToDouble(_positionZField.GetValue(v));
                            }
                        }
                        catch { }
                        _positions.Add(pos);
                    }
                    NormalizePositions();

                    Array colors = Array.CreateInstance(_colorType, _lampCount);
                    int[] indexes = new int[_lampCount];
                    for (int i = 0; i < _lampCount; i++) indexes[i] = i;
                    _colorArray = colors;
                    _lampIndexes = indexes;
                    _boxedColor = Activator.CreateInstance(_colorType);

                    _available = Convert.ToBoolean(_isAvailableProperty.GetValue(_lampArray, null));
                    _connected = true;
                    return true;
                }
                catch (Exception ex)
                {
                    _lastError = UnwrapMessage(ex);
                    _connected = false;
                    _lampArray = null;
                    return false;
                }
            }
        }

        private void NormalizePositions()
        {
            if (_positions.Count == 0) return;
            double minX = double.MaxValue, maxX = double.MinValue;
            double minY = double.MaxValue, maxY = double.MinValue;
            for (int i = 0; i < _positions.Count; i++)
            {
                LampPosition p = _positions[i];
                if (p.X < minX) minX = p.X;
                if (p.X > maxX) maxX = p.X;
                if (p.Y < minY) minY = p.Y;
                if (p.Y > maxY) maxY = p.Y;
            }
            double w = Math.Max(1e-9, maxX - minX);
            double h = Math.Max(1e-9, maxY - minY);
            for (int i = 0; i < _positions.Count; i++)
            {
                _positions[i].XNorm = (_positions[i].X - minX) / w;
                _positions[i].YNorm = (_positions[i].Y - minY) / h;
            }
        }

        /// <summary>刷新 Windows 当前是否允许本应用控制键盘。</summary>
        public bool RefreshAvailability()
        {
            lock (_sync)
            {
                if (!_connected || _lampArray == null)
                {
                    _available = false;
                    return false;
                }
                try
                {
                    _available = Convert.ToBoolean(_isAvailableProperty.GetValue(_lampArray, null));
                }
                catch (Exception ex)
                {
                    _lastError = UnwrapMessage(ex);
                    _available = false;
                }
                return _available;
            }
        }

        /// <summary>
        /// 通过官方 LampArray API 写入全部灯珠颜色。
        /// 若 Windows 当前未把控制权交给本应用（IsAvailable=false），不会发送任何内容，返回 false。
        /// </summary>
        public bool UpdateColors(RgbColor[] colors)
        {
            lock (_sync)
            {
                if (_disposed || !_connected || _lampArray == null)
                    return false;
                if (colors == null || colors.Length != _lampCount)
                    return false;

                try
                {
                    _available = Convert.ToBoolean(_isAvailableProperty.GetValue(_lampArray, null));
                    if (!_available)
                        return false;

                    if (_setColorsForIndicesMethod != null)
                    {
                        for (int i = 0; i < _lampCount; i++)
                        {
                            SetBoxedColor(colors[i]);
                            _colorArray.SetValue(_boxedColor, i);
                        }
                        _setColorsForIndicesMethod.Invoke(_lampArray, new object[] { _colorArray, _lampIndexes });
                    }
                    else
                    {
                        object[] args = new object[2];
                        for (int i = 0; i < _lampCount; i++)
                        {
                            SetBoxedColor(colors[i]);
                            args[0] = i;
                            args[1] = _boxedColor;
                            _setColorForIndexMethod.Invoke(_lampArray, args);
                        }
                    }
                    return true;
                }
                catch (Exception ex)
                {
                    _lastError = UnwrapMessage(ex);
                    return false;
                }
            }
        }

        private void SetBoxedColor(RgbColor c)
        {
            SetColorByte(_colorAField, _colorAProperty, (byte)255);
            SetColorByte(_colorRField, _colorRProperty, c.R);
            SetColorByte(_colorGField, _colorGProperty, c.G);
            SetColorByte(_colorBField, _colorBProperty, c.B);
        }

        private void SetColorByte(FieldInfo field, PropertyInfo property, byte value)
        {
            if (field != null)
                field.SetValue(_boxedColor, value);
            else
                property.SetValue(_boxedColor, value, null);
        }

        public void Disconnect()
        {
            lock (_sync)
            {
                _connected = false;
                _available = false;
                _lampArray = null;
                _colorArray = null;
                _lampIndexes = null;
                _boxedColor = null;
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            Disconnect();
        }

        private static string UnwrapMessage(Exception ex)
        {
            while (ex is TargetInvocationException && ex.InnerException != null)
                ex = ex.InnerException;
            if (ex is AggregateException && ex.InnerException != null)
                ex = ex.InnerException;
            return ex.Message;
        }
    }
}
