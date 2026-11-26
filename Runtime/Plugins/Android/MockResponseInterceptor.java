package net.empower.mobile.ads.unity;

import android.util.Log;

import androidx.annotation.NonNull;

import java.io.IOException;

import okhttp3.Interceptor;
import okhttp3.MediaType;
import okhttp3.Protocol;
import okhttp3.Request;
import okhttp3.Response;
import okhttp3.ResponseBody;

/**
 * OkHttp interceptor that returns a canned "appview" response so the SDK can run against mock ad
 * configuration instead of the live backend. Mirrors the native sample's MockResponseInterceptor,
 * except the JSON is supplied from Unity as a string (no Android assets). Only requests whose URL
 * contains {@code urlPattern} (e.g. "appview") are mocked — everything else proceeds to the network
 * unchanged, and any failure while building the mock falls back to the real request.
 *
 * <p>Register it via {@code EMAManager.INSTANCE.addNetworkInterceptor(...)} <b>before</b>
 * {@code EMAManager.init(...)}; see {@link EmpowerAdsBridge#registerMockAppView(String)}.</p>
 */
public final class MockResponseInterceptor implements Interceptor {

    private static final String TAG = "MockInterceptor";
    private static final MediaType JSON = MediaType.get("application/json");

    private final String json;
    private final String urlPattern;

    public MockResponseInterceptor(String json, String urlPattern) {
        this.json = json != null ? json : "";
        this.urlPattern = urlPattern;
    }

    @NonNull
    @Override
    public Response intercept(@NonNull Chain chain) throws IOException {
        Request request = chain.request();

        // Only intercept matching URLs; let everything else hit the network.
        if (urlPattern != null && !urlPattern.isEmpty()
                && !request.url().toString().contains(urlPattern)) {
            return chain.proceed(request);
        }

        Log.d(TAG, "Intercepting request: " + request.url());

        try {
            Response response = new Response.Builder()
                    .code(200)
                    .message("OK (Mock)")
                    .request(request)
                    .protocol(Protocol.HTTP_1_1)
                    .body(ResponseBody.create(JSON, json))
                    .build();
            Log.d(TAG, "Returning mock response");
            return response;
        } catch (Exception e) {
            // Fail open like the native sample: fall back to the real request.
            Log.e(TAG, "Failed to build mock response, proceeding with real request", e);
            return chain.proceed(request);
        }
    }
}
