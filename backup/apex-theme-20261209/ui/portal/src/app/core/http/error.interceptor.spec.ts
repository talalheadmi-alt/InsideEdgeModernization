import { HttpClient, HttpContext, HttpErrorResponse, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { firstValueFrom } from 'rxjs';
import { ToastService } from '../services/toast.service';
import { errorInterceptor, errorToastFor } from './error.interceptor';
import { SKIP_ERROR_TOAST } from './http-context';

describe('errorInterceptor', () => {
  let http: HttpTestingController;
  let client: HttpClient;
  let toasts: jasmine.SpyObj<ToastService>;

  beforeEach(() => {
    toasts = jasmine.createSpyObj<ToastService>('ToastService', ['error', 'success', 'info', 'warning', 'dismiss']);
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([errorInterceptor])),
        provideHttpClientTesting(),
        { provide: ToastService, useValue: toasts },
      ],
    });
    http = TestBed.inject(HttpTestingController);
    client = TestBed.inject(HttpClient);
  });

  afterEach(() => http.verify());

  async function fail(status: number, body: object | null = null, context?: HttpContext): Promise<void> {
    const call = firstValueFrom(client.get('/api/x', { context })).catch(() => undefined);
    const request = http.expectOne('/api/x');
    if (status === 0) {
      request.error(new ProgressEvent('error'), { status: 0 });
    } else {
      request.flush(body, { status, statusText: 'Error' });
    }
    await call;
  }

  it('shows a toast for network errors', async () => {
    await fail(0);
    expect(toasts.error).toHaveBeenCalledWith("Can't reach the server", jasmine.any(Object));
  });

  it('shows a toast with the reference for server errors', async () => {
    await fail(500, { code: 'server.error', traceId: '00-trace-01' });
    expect(toasts.error).toHaveBeenCalledWith('Something went wrong. Try again.', { description: 'Reference: 00-trace-01' });
  });

  it('shows a toast for 403 and 429', async () => {
    await fail(403);
    await fail(429);
    expect(toasts.error).toHaveBeenCalledTimes(2);
  });

  it('leaves 400, 401, 404 and 409 to the page', async () => {
    await fail(400);
    await fail(401);
    await fail(404);
    await fail(409);
    expect(toasts.error).not.toHaveBeenCalled();
  });

  it('skips requests that handle their own errors', async () => {
    await fail(500, null, new HttpContext().set(SKIP_ERROR_TOAST, true));
    expect(toasts.error).not.toHaveBeenCalled();
  });

  it('describes database outages', () => {
    const toast = errorToastFor(new HttpErrorResponse({ status: 503, error: { code: 'database.unavailable' } }));
    expect(toast?.title).toBe('The database is not available right now.');
  });
});
