import { Injectable } from '@angular/core';
import { ExternalToast, toast } from '@spartan-ng/brain/sonner';

export interface ToastAction {
  label: string;
  onClick: () => void;
}

export interface ToastOptions {
  description?: string;
  action?: ToastAction;
  /** Milliseconds; Infinity keeps the toast until it is closed. */
  duration?: number;
  id?: string | number;
}

/** Short notifications shown by `app-toaster`. Wraps spartan-ng brain sonner so pages never depend on it. */
@Injectable({ providedIn: 'root' })
export class ToastService {
  success(message: string, options?: ToastOptions): string | number {
    return toast.success(message, this.map(options));
  }

  error(message: string, options?: ToastOptions): string | number {
    return toast.error(message, this.map(options));
  }

  info(message: string, options?: ToastOptions): string | number {
    return toast.info(message, this.map(options));
  }

  warning(message: string, options?: ToastOptions): string | number {
    return toast.warning(message, this.map(options));
  }

  dismiss(id?: string | number): void {
    toast.dismiss(id);
  }

  private map(options: ToastOptions | undefined): ExternalToast {
    if (!options) return {};
    const mapped: ExternalToast = {};
    if (options.description) mapped.description = options.description;
    if (options.duration !== undefined) mapped.duration = options.duration;
    if (options.id !== undefined) mapped.id = options.id;
    if (options.action) {
      const action = options.action;
      mapped.action = { label: action.label, onClick: () => action.onClick() };
    }
    return mapped;
  }
}
