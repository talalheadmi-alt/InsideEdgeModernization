import { HttpErrorResponse } from '@angular/common/http';
import { ProblemCodes, problemMessage, toApiProblem } from './api-problem';

describe('toApiProblem', () => {
  it('maps a ProblemDetails body with code, traceId and validation errors', () => {
    const error = new HttpErrorResponse({
      status: 400,
      error: {
        title: 'One or more validation errors occurred.',
        detail: 'One or more fields are invalid.',
        code: 'validation.failed',
        traceId: '00-abc-01',
        errors: { picCd: ['Too long.'], '': ['Form error.'] },
      },
    });

    const problem = toApiProblem(error);

    expect(problem.status).toBe(400);
    expect(problem.code).toBe(ProblemCodes.validationFailed);
    expect(problem.traceId).toBe('00-abc-01');
    expect(problem.errors).toEqual({ picCd: ['Too long.'], '': ['Form error.'] });
    expect(problem.detail).toBe('One or more fields are invalid.');
  });

  it('treats status 0 as a network error', () => {
    const problem = toApiProblem(new HttpErrorResponse({ status: 0, error: new ProgressEvent('error') }));
    expect(problem.status).toBe(0);
    expect(problem.code).toBe(ProblemCodes.network);
    expect(problem.detail).toContain("Can't reach the server");
  });

  it('parses a JSON string body', () => {
    const problem = toApiProblem(new HttpErrorResponse({ status: 409, error: '{"code":"record.duplicate","detail":"Exists."}' }));
    expect(problem.code).toBe(ProblemCodes.duplicate);
    expect(problem.detail).toBe('Exists.');
  });

  it('keeps the status for bodies without problem details', () => {
    const problem = toApiProblem(new HttpErrorResponse({ status: 429, statusText: 'Too Many Requests', error: null }));
    expect(problem.status).toBe(429);
    expect(problem.code).toBeUndefined();
    expect(problem.title).toBe('Too Many Requests');
  });

  it('handles non-HTTP errors', () => {
    expect(toApiProblem(new Error('boom'))).toEqual({ status: -1, detail: 'boom' });
  });
});

describe('problemMessage', () => {
  it('prefers detail, then form errors, then field errors, then title', () => {
    expect(problemMessage({ status: 400, detail: 'Detail' })).toBe('Detail');
    expect(problemMessage({ status: 400, errors: { '': ['Form'] } })).toBe('Form');
    expect(problemMessage({ status: 400, errors: { name: ['Field'] } })).toBe('Field');
    expect(problemMessage({ status: 404, title: 'Not Found' })).toBe('Not Found');
    expect(problemMessage({ status: 500 }, 'Fallback')).toBe('Fallback');
  });
});
