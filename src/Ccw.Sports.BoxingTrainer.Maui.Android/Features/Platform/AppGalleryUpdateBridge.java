package com.cardiocanwait.starterkit.mauihuawei;

import android.content.Context;
import android.content.Intent;

import java.io.Serializable;
import java.lang.reflect.InvocationHandler;
import java.lang.reflect.Method;
import java.lang.reflect.Proxy;

/** Bridges Huawei's callback SDK to the C# store-availability adapter without displaying Huawei UI. */
public final class AppGalleryUpdateBridge {
    public interface Listener {
        void onUpdateAvailable(String version, long versionCode);
        void onUnavailable();
    }

    private AppGalleryUpdateBridge() { }

    private static final Object CALLBACK_LOCK = new Object();
    private static long nextGeneration;
    private static long activeGeneration;
    private static Object activeClient;

    public static long check(Context context, Listener listener) {
        final long generation;
        synchronized (CALLBACK_LOCK) {
            generation = ++nextGeneration;
            if (activeClient != null) {
                releaseCallback(activeClient);
            }
            activeGeneration = generation;
            activeClient = null;
        }
        try {
            // Keep this optional store SDK out of non-Huawei app packages while calling its documented Java API.
            Class<?> josApps = Class.forName("com.huawei.hms.jos.JosApps");
            Class<?> callbackType = Class.forName("com.huawei.updatesdk.service.otaupdate.CheckUpdateCallBack");
            Object client = josApps.getMethod("getAppUpdateClient", Context.class).invoke(null, context);
            if (client == null) {
                finish(generation, null, listener, null, 0);
                return generation;
            }

            synchronized (CALLBACK_LOCK) {
                if (activeGeneration != generation) {
                    return generation;
                }
                activeClient = client;
            }

            InvocationHandler callback = new InvocationHandler() {
                @Override
                public Object invoke(Object proxy, Method method, Object[] arguments) {
                    if (method.getDeclaringClass() == Object.class) {
                        switch (method.getName()) {
                            case "equals": return proxy == (arguments == null ? null : arguments[0]);
                            case "hashCode": return System.identityHashCode(proxy);
                            case "toString": return "AppGalleryUpdateCallback@" + generation;
                            default: return null;
                        }
                    }
                    if ("onUpdateInfo".equals(method.getName()) && arguments != null && arguments.length > 0 && arguments[0] instanceof Intent) {
                        Intent intent = (Intent) arguments[0];
                        try {
                            Serializable value = intent.getIntExtra("status", -1) == 7
                                ? intent.getSerializableExtra("updatesdk_update_info")
                                : null;
                            if (value != null && "com.huawei.updatesdk.service.appmgr.bean.ApkUpgradeInfo".equals(value.getClass().getName())) {
                                String version = (String) value.getClass().getMethod("getVersion_").invoke(value);
                                Object versionCodeValue = value.getClass().getMethod("getVersionCode_").invoke(value);
                                if (versionCodeValue instanceof Number && version != null && !version.trim().isEmpty()) {
                                    Number versionCode = (Number) versionCodeValue;
                                    if (versionCode.longValue() > 0) {
                                        finish(generation, client, listener, version, versionCode.longValue());
                                    } else {
                                        finish(generation, client, listener, null, 0);
                                    }
                                } else {
                                    finish(generation, client, listener, null, 0);
                                }
                            } else {
                                finish(generation, client, listener, null, 0);
                            }
                        } catch (ReflectiveOperationException | RuntimeException exception) {
                            finish(generation, client, listener, null, 0);
                        }
                        return null;
                    } else if ("onMarketStoreError".equals(method.getName()) || "onUpdateStoreError".equals(method.getName())) {
                        finish(generation, client, listener, null, 0);
                    }
                    return null;
                }
            };
            Object proxy = Proxy.newProxyInstance(callbackType.getClassLoader(), new Class<?>[] { callbackType }, callback);
            client.getClass().getMethod("checkAppUpdate", Context.class, callbackType).invoke(client, context, proxy);
        } catch (ReflectiveOperationException | LinkageError | RuntimeException exception) {
            finish(generation, null, listener, null, 0);
        }
        return generation;
    }

    public static void cancel(long generation) {
        synchronized (CALLBACK_LOCK) {
            if (activeGeneration != generation || activeClient == null) {
                return;
            }
            releaseCallback(activeClient);
            activeClient = null;
            activeGeneration = ++nextGeneration;
        }
    }

    private static void finish(long generation, Object client, Listener listener, String version, long versionCode) {
        synchronized (CALLBACK_LOCK) {
            if (activeGeneration != generation || (client != null && activeClient != client)) {
                if (client != null && activeClient == null) {
                    releaseCallback(client);
                }
                return;
            }
            Object currentClient = activeClient;
            activeClient = null;
            activeGeneration = ++nextGeneration;
            if (currentClient != null) {
                releaseCallback(currentClient);
            }
            if (version != null && versionCode > 0) {
                listener.onUpdateAvailable(version, versionCode);
            } else {
                listener.onUnavailable();
            }
        }
    }

    private static void releaseCallback(Object client) {
        try {
            client.getClass().getMethod("releaseCallBack").invoke(client);
        } catch (ReflectiveOperationException exception) {
            // Releasing the callback is best-effort after the SDK has returned an update result.
        }
    }
}
