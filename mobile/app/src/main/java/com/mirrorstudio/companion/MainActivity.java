package com.mirrorstudio.companion;

import android.app.Activity;
import android.content.Intent;
import android.graphics.Color;
import android.graphics.Typeface;
import android.graphics.drawable.GradientDrawable;
import android.media.projection.MediaProjectionManager;
import android.os.Build;
import android.os.Bundle;
import android.os.Handler;
import android.provider.Settings;
import android.text.TextUtils;
import android.view.Gravity;
import android.view.View;
import android.widget.Button;
import android.widget.LinearLayout;
import android.widget.ScrollView;
import android.widget.TextView;
import java.net.Inet4Address;
import java.net.NetworkInterface;
import java.security.SecureRandom;
import java.util.ArrayList;
import java.util.Collections;

public final class MainActivity extends Activity {
    private static final int REQUEST_CAPTURE = 41;
    private TextView state, addresses, access;
    private Button toggle;
    private final Handler handler = new Handler();
    private String pendingKey;
    private final Runnable refresh = new Runnable() { public void run() { update(); handler.postDelayed(this, 1500); } };

    @Override public void onCreate(Bundle saved) {
        super.onCreate(saved);
        getWindow().setStatusBarColor(Color.rgb(5, 29, 57));
        getWindow().setNavigationBarColor(Color.rgb(5, 29, 57));
        ScrollView scroll = new ScrollView(this); scroll.setFillViewport(true);
        LinearLayout body = new LinearLayout(this); body.setOrientation(LinearLayout.VERTICAL);
        body.setPadding(dp(24), dp(32), dp(24), dp(32));
        body.setBackground(new GradientDrawable(GradientDrawable.Orientation.TL_BR, new int[]{0xff062b51,0xff126eae,0xff061f40}));
        scroll.addView(body); setContentView(scroll);
        TextView eyebrow = label("MIRROR STUDIO  /  ANDROID", 12, 0xffa5dbf5, true); body.addView(eyebrow);
        TextView title = label("映窗手机端", 34, Color.WHITE, true); space(body,14); body.addView(title);
        body.addView(label("让手机画面安全地延伸到电脑。每次开始投屏都由你在手机上确认。", 16, 0xffd6edff, false));
        space(body,28);
        LinearLayout card = card(); body.addView(card);
        card.addView(label("连接状态", 13, 0xff9bdafa, true));
        state = label("尚未开始", 23, Color.WHITE, true); space(card,7); card.addView(state);
        space(card,12); card.addView(label("电脑与手机先接入同一可信 VPN 或局域网。启动后，把下方地址粘贴到电脑浏览器。",14,0xffcce3f4,false));
        space(body,18);
        LinearLayout linkCard = card(); body.addView(linkCard);
        linkCard.addView(label("电脑端连接地址",13,0xff9bdafa,true)); space(linkCard,10);
        addresses = label("正在读取网络地址…",15,Color.WHITE,false); addresses.setTextIsSelectable(true); linkCard.addView(addresses);
        space(linkCard,14);
        Button share = button("分享连接地址", false); linkCard.addView(share);
        share.setOnClickListener(v -> { String url=firstUrl(); if(url.isEmpty()) return; Intent i=new Intent(Intent.ACTION_SEND); i.setType("text/plain"); i.putExtra(Intent.EXTRA_TEXT,url); startActivity(Intent.createChooser(i,"分享映窗地址")); });
        space(body,18);
        LinearLayout controlCard = card(); body.addView(controlCard);
        controlCard.addView(label("远程操作权限",13,0xff9bdafa,true)); space(controlCard,7);
        access = label("检查中…",15,Color.WHITE,false); controlCard.addView(access); space(controlCard,12);
        Button grant = button("打开无障碍设置",false); controlCard.addView(grant);
        grant.setOnClickListener(v -> startActivity(new Intent(Settings.ACTION_ACCESSIBILITY_SETTINGS)));
        space(body,24);
        toggle = button("开始共享手机画面",true); body.addView(toggle);
        toggle.setOnClickListener(v -> { if(CaptureService.running) { Intent stop=new Intent(this,CaptureService.class); stop.setAction(CaptureService.STOP); startService(stop); } else { pendingKey=randomKey(); MediaProjectionManager manager=(MediaProjectionManager)getSystemService(MEDIA_PROJECTION_SERVICE); startActivityForResult(manager.createScreenCaptureIntent(),REQUEST_CAPTURE); } });
        space(body,18);
        body.addView(label("共享期间会显示系统通知。你随时可以在这里停止。远程点击与滑动只有在你手动开启无障碍权限后才有效。",13,0xffc2def2,false));
        if(Build.VERSION.SDK_INT>=33 && checkSelfPermission("android.permission.POST_NOTIFICATIONS")!=getPackageManager().PERMISSION_GRANTED) requestPermissions(new String[]{"android.permission.POST_NOTIFICATIONS"},52);
    }
    @Override protected void onResume() { super.onResume(); handler.post(refresh); }
    @Override protected void onPause() { handler.removeCallbacks(refresh); super.onPause(); }
    @Override protected void onActivityResult(int request,int result,Intent data) { super.onActivityResult(request,result,data); if(request==REQUEST_CAPTURE && result==RESULT_OK && data!=null) { Intent service=new Intent(this,CaptureService.class); service.setAction(CaptureService.START); service.putExtra("resultCode",result); service.putExtra("data",data); service.putExtra("key",pendingKey); if(Build.VERSION.SDK_INT>=26) startForegroundService(service); else startService(service); } }
    private void update() {
        boolean on=CaptureService.running;
        state.setText(on?"正在共享 · 电脑可连接":"尚未开始");
        access.setText(ControlService.available()?"已开启 · 电脑可点击和滑动":"尚未开启 · 当前只能查看画面");
        toggle.setText(on?"停止共享":"开始共享手机画面");
        ArrayList<String> urls=urls();
        addresses.setText(on?TextUtils.join(String.valueOf((char)10)+(char)10,urls):"启动共享后显示连接地址");
    }
    private String firstUrl() { ArrayList<String> list=urls(); return CaptureService.running && !list.isEmpty()?list.get(0):""; }
    private ArrayList<String> urls() {
        ArrayList<String> list=new ArrayList<>(); if(!CaptureService.running) return list;
        try { for(NetworkInterface net:Collections.list(NetworkInterface.getNetworkInterfaces())) { if(!net.isUp()||net.isLoopback())continue; for(java.net.InetAddress a:Collections.list(net.getInetAddresses())) if(a instanceof Inet4Address&&!a.isLoopbackAddress())list.add("http://"+a.getHostAddress()+":8848/?key="+CaptureService.key); } } catch(Exception ignored) { }
        return list;
    }
    private static String randomKey() { byte[] b=new byte[16]; new SecureRandom().nextBytes(b); StringBuilder s=new StringBuilder(); for(byte n:b)s.append(String.format("%02x",n&255)); return s.toString(); }
    private LinearLayout card() { LinearLayout l=new LinearLayout(this); l.setOrientation(LinearLayout.VERTICAL); l.setPadding(dp(20),dp(20),dp(20),dp(20)); GradientDrawable bg=new GradientDrawable(); bg.setColor(0x99376796); bg.setCornerRadius(dp(24)); bg.setStroke(dp(1),0x99b6eaff); l.setBackground(bg); return l; }
    private Button button(String text,boolean primary) { Button b=new Button(this); b.setText(text); b.setTextSize(15); b.setTextColor(primary?0xff073359:Color.WHITE); b.setAllCaps(false); GradientDrawable g=new GradientDrawable(GradientDrawable.Orientation.LEFT_RIGHT, primary?new int[]{0xffdef7ff,0xff7dd5ff}:new int[]{0x663b8bc2,0x663b8bc2}); g.setCornerRadius(dp(20)); g.setStroke(dp(1),0x88ceefff); b.setBackground(g); b.setMinHeight(dp(52)); return b; }
    private TextView label(String text,int size,int color,boolean bold) { TextView t=new TextView(this); t.setText(text); t.setTextSize(size); t.setTextColor(color); t.setLineSpacing(dp(3),1); if(bold)t.setTypeface(Typeface.DEFAULT,Typeface.BOLD); return t; }
    private void space(LinearLayout l,int d) { View v=new View(this); l.addView(v,new LinearLayout.LayoutParams(1,dp(d))); }
    private int dp(int v) { return Math.round(v*getResources().getDisplayMetrics().density); }
}
