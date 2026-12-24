import { useEffect, useRef, useState, type RefObject } from 'react';

/** A phone takes the picture with its own camera app; a computer shows the camera right in the circle. */
const hasLiveCamera = () => typeof navigator !== 'undefined' && !!navigator.mediaDevices?.getUserMedia
  && typeof window.matchMedia === 'function' && window.matchMedia('(hover: hover) and (pointer: fine)').matches;

/**
 * Taking the picture: the camera on screen (`stream`, shown in `video`) where there is one, else the phone's own camera
 * app through the file field `phoneCamera`.
 */
export function useCamera(phoneCamera: RefObject<HTMLInputElement | null>, onShot: (picture: Blob) => void, onProblem: (problem: string) => void) {
  const video = useRef<HTMLVideoElement>(null);
  const [stream, setStream] = useState<MediaStream | null>(null);

  const here = useRef(true);
  useEffect(() => { here.current = true; return () => { here.current = false; }; }, []);
  // the camera is let go when it is no longer on screen
  useEffect(() => {
    if (!stream) return;
    if (video.current) { video.current.srcObject = stream; void video.current.play().catch(() => undefined); }
    return () => stream.getTracks().forEach(track => track.stop());
  }, [stream]);

  async function take() {
    onProblem('');
    if (!hasLiveCamera()) { phoneCamera.current?.click(); return; }
    try {
      const opened = await navigator.mediaDevices.getUserMedia({ video: { facingMode: 'user', width: { ideal: 1280 }, height: { ideal: 960 } }, audio: false });
      // left before allowing it: the camera is let go at once
      if (!here.current) opened.getTracks().forEach(track => track.stop()); else setStream(opened);
    } catch { onProblem('Não conseguimos abrir a câmera. Libere o acesso a ela no navegador ou escolha uma foto da galeria.'); }
  }
  function shoot() {
    const element = video.current;
    if (!element || element.videoWidth === 0) return;
    const canvas = document.createElement('canvas');
    canvas.width = element.videoWidth;
    canvas.height = element.videoHeight;
    const context = canvas.getContext('2d');
    if (!context) return;
    // as in a mirror, the way the person saw themselves
    context.translate(canvas.width, 0);
    context.scale(-1, 1);
    context.drawImage(element, 0, 0);
    setStream(null);
    canvas.toBlob(blob => { if (blob) onShot(blob); }, 'image/jpeg', 0.92);
  }

  return { stream, video, take, shoot, stop: () => setStream(null) };
}
