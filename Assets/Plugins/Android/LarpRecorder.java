package com.larpilla.vr;

import android.app.Activity;
import android.content.ContentResolver;
import android.content.ContentValues;
import android.media.Image;
import android.media.MediaCodec;
import android.media.MediaCodecInfo;
import android.media.MediaFormat;
import android.media.MediaMuxer;
import android.net.Uri;
import android.os.ParcelFileDescriptor;
import android.provider.MediaStore;
import android.util.Log;
import java.io.OutputStream;
import java.nio.ByteBuffer;
import java.nio.ByteOrder;
import java.util.ArrayDeque;
import java.util.concurrent.ArrayBlockingQueue;
import java.util.concurrent.LinkedBlockingQueue;

/**
 * Makes an MP4 in the headset's Movies folder from raw pictures and sound. The game only ever copies data in; encoding
 * and writing happen on one worker thread that owns both encoders and the file. Needs no storage permission.
 */
public final class LarpRecorder {
    private static final String TAG = "LarpRecorder";

    private static final class Piece { ByteBuffer picture; short[] sound; long us; boolean end; }
    private static final class Ready { boolean video; ByteBuffer data; MediaCodec.BufferInfo info; }

    private final LinkedBlockingQueue<Piece> work = new LinkedBlockingQueue<>();
    private final ArrayBlockingQueue<ByteBuffer> spare = new ArrayBlockingQueue<>(5);
    private final ArrayDeque<Ready> early = new ArrayDeque<>();
    private ContentResolver resolver; private Uri uri; private ParcelFileDescriptor file; private MediaMuxer muxer; private MediaCodec video, audio; private Thread worker;
    private int w, h, channels, rate, videoTrack = -1, audioTrack = -1; private boolean writing, closed; private volatile String error = "";

    /** Returns what went wrong, or nothing. */
    public String start(Activity activity, String name, int width, int height, int fps, int bits, int sampleRate, int soundChannels) {
        try {
            w = width; h = height; rate = sampleRate; channels = soundChannels; resolver = activity.getApplicationContext().getContentResolver();
            ContentValues v = new ContentValues(); v.put(MediaStore.MediaColumns.DISPLAY_NAME, name); v.put(MediaStore.MediaColumns.MIME_TYPE, "video/mp4"); v.put(MediaStore.MediaColumns.RELATIVE_PATH, "Movies/LARPILLA"); v.put(MediaStore.MediaColumns.IS_PENDING, 1);
            uri = resolver.insert(MediaStore.Video.Media.EXTERNAL_CONTENT_URI, v); if (uri == null) return "no place for the film"; file = resolver.openFileDescriptor(uri, "rw"); muxer = new MediaMuxer(file.getFileDescriptor(), MediaMuxer.OutputFormat.MUXER_OUTPUT_MPEG_4);
            MediaFormat f = MediaFormat.createVideoFormat(MediaFormat.MIMETYPE_VIDEO_AVC, w, h); f.setInteger(MediaFormat.KEY_COLOR_FORMAT, MediaCodecInfo.CodecCapabilities.COLOR_FormatYUV420Flexible); f.setInteger(MediaFormat.KEY_BIT_RATE, bits); f.setInteger(MediaFormat.KEY_FRAME_RATE, fps); f.setInteger(MediaFormat.KEY_I_FRAME_INTERVAL, 1);
            f.setInteger(MediaFormat.KEY_COLOR_STANDARD, MediaFormat.COLOR_STANDARD_BT709); f.setInteger(MediaFormat.KEY_COLOR_RANGE, MediaFormat.COLOR_RANGE_LIMITED); f.setInteger(MediaFormat.KEY_COLOR_TRANSFER, MediaFormat.COLOR_TRANSFER_SDR_VIDEO);
            video = MediaCodec.createEncoderByType(MediaFormat.MIMETYPE_VIDEO_AVC); video.configure(f, null, null, MediaCodec.CONFIGURE_FLAG_ENCODE); video.start();
            MediaFormat a = MediaFormat.createAudioFormat(MediaFormat.MIMETYPE_AUDIO_AAC, rate, channels); a.setInteger(MediaFormat.KEY_AAC_PROFILE, MediaCodecInfo.CodecProfileLevel.AACObjectLC); a.setInteger(MediaFormat.KEY_BIT_RATE, 160000); a.setInteger(MediaFormat.KEY_MAX_INPUT_SIZE, 16384);
            audio = MediaCodec.createEncoderByType(MediaFormat.MIMETYPE_AUDIO_AAC); audio.configure(a, null, null, MediaCodec.CONFIGURE_FLAG_ENCODE); audio.start();
            for (int i = 0; i < 5; i++) spare.add(ByteBuffer.allocateDirect(w * h * 3 / 2)); worker = new Thread(this::run, "LarpRecorder"); worker.start(); return "";
        } catch (Exception e) { Log.w(TAG, "start", e); close(); return String.valueOf(e.getMessage()); }
    }

    /** Copies one NV12 picture. False when the encoder is behind and this one is skipped. */
    public boolean frame(ByteBuffer nv12, long us) {
        ByteBuffer b = spare.poll(); if (b == null || closed) return false; b.clear(); nv12.rewind(); nv12.limit(Math.min(nv12.capacity(), b.capacity())); b.put(nv12); b.flip(); Piece p = new Piece(); p.picture = b; p.us = us; work.add(p); return true;
    }
    public void sound(short[] pcm, long us) { if (closed || work.size() > 200) return; Piece p = new Piece(); p.sound = pcm.clone(); p.us = us; work.add(p); }

    /** Waits for the last picture, closes the file and shows it to the gallery. Returns what went wrong, or nothing. */
    public String finish() {
        Piece end = new Piece(); end.end = true; work.add(end); try { worker.join(15000); } catch (InterruptedException e) { Thread.currentThread().interrupt(); }
        if (worker.isAlive()) error = "the encoder did not finish"; boolean good = error.isEmpty() && writing; try { if (writing) muxer.stop(); } catch (Exception e) { good = false; error = String.valueOf(e.getMessage()); }
        if (good) { ContentValues v = new ContentValues(); v.put(MediaStore.MediaColumns.IS_PENDING, 0); resolver.update(uri, v, null, null); uri = null; } else if (error.isEmpty()) error = "nothing was filmed"; return error;
    }

    /** Lets go of everything. A film that was not finished is removed. */
    public void close() {
        if (closed) return; closed = true; quietly(() -> { if (worker != null && worker.isAlive()) worker.interrupt(); }); quietly(() -> { if (video != null) video.release(); }); quietly(() -> { if (audio != null) audio.release(); }); quietly(() -> { if (muxer != null) muxer.release(); }); quietly(() -> { if (file != null) file.close(); }); quietly(() -> { if (uri != null) resolver.delete(uri, null, null); });
    }
    private interface Try { void run() throws Exception; }
    private static void quietly(Try t) { try { t.run(); } catch (Exception e) { Log.w(TAG, String.valueOf(e.getMessage())); } }

    // ---- the worker -------------------------------------------------------------------------------------------------

    private void run() {
        long last = 0;
        try {
            while (true) {
                Piece p = work.take(); last = Math.max(last, p.us);
                if (p.end) { signalEnd(video, last + 1000); signalEnd(audio, last + 1000); drain(video, true, true); drain(audio, false, true); return; }
                if (p.picture != null) { putPicture(p); spare.offer(p.picture); } else putSound(p);
                drain(video, true, false); drain(audio, false, false);
            }
        } catch (Exception e) { Log.w(TAG, "worker", e); error = String.valueOf(e); }
    }

    private int input(MediaCodec c, boolean isVideo) { for (int tries = 0; tries < 200; tries++) { int i = c.dequeueInputBuffer(5000); if (i >= 0) return i; drain(c, isVideo, false); } throw new IllegalStateException("the encoder is stuck"); }
    private void signalEnd(MediaCodec c, long us) { int i = input(c, c == video); c.queueInputBuffer(i, 0, 0, us, MediaCodec.BUFFER_FLAG_END_OF_STREAM); }

    private void putPicture(Piece p) {
        int i = input(video, true); Image image = video.getInputImage(i); if (image == null) throw new IllegalStateException("no picture buffer"); Image.Plane[] planes = image.getPlanes(); ByteBuffer src = p.picture;
        ByteBuffer y = planes[0].getBuffer(); int stride = planes[0].getRowStride(); for (int r = 0; r < h; r++) row(src, r * w, w, y, r * stride);
        ByteBuffer u = planes[1].getBuffer(), v = planes[2].getBuffer(); int us = planes[1].getRowStride(), vs = planes[2].getRowStride(), step = planes[1].getPixelStride(), top = w * h;
        for (int r = 0; r < h / 2; r++) {
            int from = top + r * w;
            if (step == 2 && src.order() != null) { for (int x = 0; x < w / 2; x++) { u.put(r * us + x * 2, src.get(from + x * 2)); v.put(r * vs + x * 2, src.get(from + x * 2 + 1)); } }
            else for (int x = 0; x < w / 2; x++) { u.put(r * us + x * step, src.get(from + x * 2)); v.put(r * vs + x * planes[2].getPixelStride(), src.get(from + x * 2 + 1)); }
        }
        video.queueInputBuffer(i, 0, w * h * 3 / 2, p.us, 0);
    }
    private static void row(ByteBuffer from, int at, int count, ByteBuffer to, int where) { from.limit(at + count); from.position(at); to.position(where); to.put(from); from.limit(from.capacity()); }

    private void putSound(Piece p) {
        int done = 0;
        while (done < p.sound.length) {
            int i = input(audio, false); ByteBuffer b = audio.getInputBuffer(i); b.clear(); b.order(ByteOrder.nativeOrder()); int n = Math.min(b.remaining() / 2, p.sound.length - done); n -= n % channels; b.asShortBuffer().put(p.sound, done, n);
            audio.queueInputBuffer(i, 0, n * 2, p.us + done / channels * 1000000L / rate, 0); done += n;
        }
    }

    private void drain(MediaCodec c, boolean isVideo, boolean toTheEnd) {
        MediaCodec.BufferInfo info = new MediaCodec.BufferInfo();
        while (true) {
            int i = c.dequeueOutputBuffer(info, toTheEnd ? 10000 : 0);
            if (i == MediaCodec.INFO_TRY_AGAIN_LATER) { if (toTheEnd) continue; return; }
            if (i == MediaCodec.INFO_OUTPUT_FORMAT_CHANGED) { int t = muxer.addTrack(c.getOutputFormat()); if (isVideo) videoTrack = t; else audioTrack = t; if (videoTrack >= 0 && audioTrack >= 0) { muxer.start(); writing = true; for (Ready r : early) write(r.video, r.data, r.info); early.clear(); } continue; }
            if (i < 0) continue;
            if ((info.flags & MediaCodec.BUFFER_FLAG_CODEC_CONFIG) == 0 && info.size > 0) {
                ByteBuffer b = c.getOutputBuffer(i); b.position(info.offset); b.limit(info.offset + info.size);
                if (writing) write(isVideo, b, info); else { Ready r = new Ready(); r.video = isVideo; r.data = ByteBuffer.allocateDirect(info.size); r.data.put(b); r.data.flip(); r.info = new MediaCodec.BufferInfo(); r.info.set(0, info.size, info.presentationTimeUs, info.flags); early.add(r); }
            }
            c.releaseOutputBuffer(i, false); if ((info.flags & MediaCodec.BUFFER_FLAG_END_OF_STREAM) != 0) return;
        }
    }
    private void write(boolean isVideo, ByteBuffer b, MediaCodec.BufferInfo info) { muxer.writeSampleData(isVideo ? videoTrack : audioTrack, b, info); }

    // ---- photos -----------------------------------------------------------------------------------------------------

    public static boolean savePhoto(Activity activity, byte[] jpg, String name) {
        ContentResolver r = activity.getApplicationContext().getContentResolver(); ContentValues v = new ContentValues(); v.put(MediaStore.MediaColumns.DISPLAY_NAME, name); v.put(MediaStore.MediaColumns.MIME_TYPE, "image/jpeg"); v.put(MediaStore.MediaColumns.RELATIVE_PATH, "Pictures/LARPILLA"); Uri u = r.insert(MediaStore.Images.Media.EXTERNAL_CONTENT_URI, v); if (u == null) return false;
        try (OutputStream o = r.openOutputStream(u)) { o.write(jpg); return true; } catch (Exception e) { Log.w(TAG, "photo", e); r.delete(u, null, null); return false; }
    }
}
