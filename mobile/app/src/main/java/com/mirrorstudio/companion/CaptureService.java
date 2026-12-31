package com.mirrorstudio.companion;

import android.app.*;
import android.content.*;
import android.graphics.*;
import android.hardware.display.DisplayManager;
import android.hardware.display.VirtualDisplay;
import android.media.Image;
import android.media.ImageReader;
import android.media.projection.MediaProjection;
import android.media.projection.MediaProjectionManager;
import android.os.*;
import android.util.DisplayMetrics;
import android.view.WindowManager;
import java.io.*;
import java.net.*;
import java.nio.ByteBuffer;
import java.nio.charset.StandardCharsets;
import java.security.MessageDigest;
import java.util.concurrent.*;

public final class CaptureService extends Service {
    public static final String START="mirror.start", STOP="mirror.stop";
    public static volatile boolean running=false;
    public static volatile String key="";
    private static final int PORT=8848;
    private MediaProjection projection;
    private VirtualDisplay display;
    private ImageReader reader;
    private HandlerThread imageThread;
    private ServerSocket server;
    private ExecutorService workers;
    private volatile byte[] frame;
    private long lastFrameAt;
    private int screenWidth,screenHeight;

    @Override public IBinder onBind(Intent intent) { return null; }
    @Override public int onStartCommand(Intent intent,int flags,int startId) {
        if(intent==null)return START_NOT_STICKY;
        if(STOP.equals(intent.getAction())) { stopSelf(); return START_NOT_STICKY; }
        if(!START.equals(intent.getAction())||running)return START_NOT_STICKY;
        try {
            key=intent.getStringExtra("key");
            if(key==null||!key.matches("[0-9a-f]{32}"))throw new IllegalArgumentException("Invalid session key");
            createNotification();
            Intent data;
            if(Build.VERSION.SDK_INT>=33)data=intent.getParcelableExtra("data",Intent.class);
            else data=intent.getParcelableExtra("data");
            int result=intent.getIntExtra("resultCode",Activity.RESULT_CANCELED);
            if(data==null||result!=Activity.RESULT_OK)throw new IllegalArgumentException("Capture permission missing");
            MediaProjectionManager manager=(MediaProjectionManager)getSystemService(MEDIA_PROJECTION_SERVICE);
            projection=manager.getMediaProjection(result,data);
            projection.registerCallback(new MediaProjection.Callback(){@Override public void onStop(){stopSelf();}},new Handler(Looper.getMainLooper()));
            WindowManager wm=(WindowManager)getSystemService(WINDOW_SERVICE);
            DisplayMetrics metrics=new DisplayMetrics(); wm.getDefaultDisplay().getRealMetrics(metrics);
            screenWidth=metrics.widthPixels; screenHeight=metrics.heightPixels;
            int width=Math.min(screenWidth,720); int height=Math.max(2,(int)((long)screenHeight*width/screenWidth));
            reader=ImageReader.newInstance(width,height,PixelFormat.RGBA_8888,2);
            imageThread=new HandlerThread("MirrorCapture"); imageThread.start();
            reader.setOnImageAvailableListener(this::onFrame,new Handler(imageThread.getLooper()));
            display=projection.createVirtualDisplay("Mirror Companion",width,height,metrics.densityDpi,DisplayManager.VIRTUAL_DISPLAY_FLAG_AUTO_MIRROR,reader.getSurface(),null,null);
            workers=Executors.newFixedThreadPool(4);
            server=new ServerSocket();server.setReuseAddress(true);server.bind(new InetSocketAddress(PORT));
            running=true;
            Thread accept=new Thread(this::serve,"MirrorHttp");accept.start();
        } catch(Exception error) { stopSelf(); }
        return START_NOT_STICKY;
    }
    private void createNotification() {
        NotificationManager nm=(NotificationManager)getSystemService(NOTIFICATION_SERVICE);
        if(Build.VERSION.SDK_INT>=26)nm.createNotificationChannel(new NotificationChannel("mirror_capture","映窗屏幕共享",NotificationManager.IMPORTANCE_LOW));
        Intent open=new Intent(this,MainActivity.class);
        int piFlags=PendingIntent.FLAG_UPDATE_CURRENT|(Build.VERSION.SDK_INT>=23?PendingIntent.FLAG_IMMUTABLE:0);
        Notification.Builder n=Build.VERSION.SDK_INT>=26?new Notification.Builder(this,"mirror_capture"):new Notification.Builder(this);
        n.setContentTitle("映窗正在共享手机画面").setContentText("点击返回应用并可随时停止共享").setSmallIcon(android.R.drawable.presence_video_online).setOngoing(true).setContentIntent(PendingIntent.getActivity(this,0,open,piFlags));
        if(Build.VERSION.SDK_INT>=29)startForeground(42,n.build(),android.content.pm.ServiceInfo.FOREGROUND_SERVICE_TYPE_MEDIA_PROJECTION);
        else startForeground(42,n.build());
    }
    private void onFrame(ImageReader r) {
        Image image=null;
        try { image=r.acquireLatestImage(); if(image==null)return;
            long now=SystemClock.elapsedRealtime();if(now-lastFrameAt<170)return;lastFrameAt=now;
            Image.Plane plane=image.getPlanes()[0]; ByteBuffer buffer=plane.getBuffer();
            int pixelStride=plane.getPixelStride(),rowStride=plane.getRowStride();
            int paddedWidth=reader.getWidth()+(rowStride-pixelStride*reader.getWidth())/pixelStride;
            Bitmap padded=Bitmap.createBitmap(paddedWidth,reader.getHeight(),Bitmap.Config.ARGB_8888);
            padded.copyPixelsFromBuffer(buffer);
            Bitmap clean=Bitmap.createBitmap(padded,0,0,reader.getWidth(),reader.getHeight());
            ByteArrayOutputStream out=new ByteArrayOutputStream();clean.compress(Bitmap.CompressFormat.JPEG,65,out);
            frame=out.toByteArray(); clean.recycle();padded.recycle();
        } catch(Exception ignored) { } finally { if(image!=null)image.close(); }
    }
    private void serve() { while(running) { try { Socket client=server.accept();workers.execute(()->handle(client)); } catch(Exception error) { if(running)break; } } }
    private void handle(Socket socket) { try(Socket s=socket) {
        s.setSoTimeout(5000); InputStream in=s.getInputStream();OutputStream out=s.getOutputStream();
        String first=readLine(in);if(first==null)return;String[] bits=first.split(" ");if(bits.length<2)return;
        String method=bits[0];URI uri=new URI(bits[1]);String query=uri.getRawQuery();String supplied=param(query,"key");
        int length=0;String line;while((line=readLine(in))!=null&&!line.isEmpty()) { if(line.toLowerCase().startsWith("content-length:"))length=Integer.parseInt(line.substring(15).trim()); }
        if(length<0||length>4096){respond(out,413,"text/plain",new byte[0]);return;}
        byte[] body=new byte[length];int at=0;while(at<length){int n=in.read(body,at,length-at);if(n<0)break;at+=n;}
        if(!MessageDigest.isEqual(key.getBytes(StandardCharsets.UTF_8),supplied.getBytes(StandardCharsets.UTF_8))){respond(out,403,"text/plain","Forbidden".getBytes(StandardCharsets.UTF_8));return;}
        String path=uri.getPath();
        if("GET".equals(method)&&"/".equals(path)) { ByteArrayOutputStream page=new ByteArrayOutputStream();try(InputStream asset=getAssets().open("viewer.html")){byte[] b=new byte[8192];int n;while((n=asset.read(b))>0)page.write(b,0,n);}respond(out,200,"text/html; charset=utf-8",page.toByteArray()); }
        else if("GET".equals(method)&&"/frame".equals(path)) { byte[] jpg=frame;respond(out,jpg==null?503:200,"image/jpeg",jpg==null?new byte[0]:jpg); }
        else if("GET".equals(method)&&"/status".equals(path)) { String json=new org.json.JSONObject().put("running",running).put("control",ControlService.available()).put("width",screenWidth).put("height",screenHeight).toString();respond(out,200,"application/json",json.getBytes(StandardCharsets.UTF_8)); }
        else if("POST".equals(method)&&"/control".equals(path)) { String params=new String(body,StandardCharsets.UTF_8);boolean ok=ControlService.action(param(params,"action"),number(params,"x"),number(params,"y"),number(params,"x2"),number(params,"y2"),screenWidth,screenHeight);respond(out,ok?200:409,"application/json",new org.json.JSONObject().put("ok",ok).toString().getBytes(StandardCharsets.UTF_8)); }
        else respond(out,404,"text/plain",new byte[0]);
    } catch(Exception ignored) { } }
    private static String param(String query,String name) { if(query==null)return "";for(String pair:query.split("&")){String[] kv=pair.split("=",2);if(kv.length==2&&kv[0].equals(name))try{return URLDecoder.decode(kv[1],"UTF-8");}catch(Exception ignored){}}return ""; }
    private static float number(String body,String name) { try{return Float.parseFloat(param(body,name));}catch(Exception error){return Float.NaN;} }
    private static String readLine(InputStream in)throws IOException { ByteArrayOutputStream b=new ByteArrayOutputStream();int c;while((c=in.read())!=-1){if(c==10)break;if(c!=13)b.write(c);if(b.size()>8192)throw new IOException("Header too long");}return c<0&&b.size()==0?null:b.toString("UTF-8"); }
    private static void respond(OutputStream out,int code,String type,byte[] data)throws IOException { String status=code==200?"OK":code==403?"Forbidden":code==404?"Not Found":code==409?"Conflict":code==413?"Too Large":"Unavailable";String nl=String.valueOf((char)13)+(char)10;String header="HTTP/1.1 "+code+" "+status+nl+"Content-Type: "+type+nl+"Content-Length: "+data.length+nl+"Cache-Control: no-store"+nl+"Connection: close"+nl+"X-Content-Type-Options: nosniff"+nl+nl;out.write(header.getBytes(StandardCharsets.US_ASCII));out.write(data);out.flush(); }
    @Override public void onDestroy() { running=false;key="";try{if(server!=null)server.close();}catch(Exception ignored){}if(workers!=null)workers.shutdownNow();if(display!=null)display.release();if(reader!=null)reader.close();if(projection!=null)projection.stop();if(imageThread!=null)imageThread.quitSafely();frame=null;super.onDestroy(); }
}
