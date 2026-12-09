import { ApiProblem, ProblemCodes, problemMessage } from '../../../core/http/api-problem';

export interface SignInError {
  message: string;
  /** Show the "Forgot password" link next to the message. */
  offerPasswordReset: boolean;
}

/** The message shown on the sign-in page for a failed sign-in. */
export function signInErrorFor(problem: ApiProblem): SignInError {
  switch (problem.code) {
    case ProblemCodes.invalidCredentials:
      return { message: problem.detail || 'The user name or password is incorrect.', offerPasswordReset: false };
    case ProblemCodes.lockedOut:
      return { message: problem.detail || 'Too many failed sign-ins. Try again later.', offerPasswordReset: false };
    case ProblemCodes.passwordExpired:
      return { message: 'Your password has expired. Request a temporary password to sign in.', offerPasswordReset: true };
    case ProblemCodes.passwordResetRequired:
      return { message: 'Your password must be reset before you can sign in. Request a temporary password.', offerPasswordReset: true };
    case ProblemCodes.directoryUnavailable:
      return { message: 'Windows sign-in is not available right now. Try again later or use your InsidEdge ID.', offerPasswordReset: false };
    case ProblemCodes.databaseUnavailable:
      return { message: 'The database is not available right now. Try again later.', offerPasswordReset: false };
    case ProblemCodes.network:
      return { message: problem.detail || "Can't reach the server. Check your connection and try again.", offerPasswordReset: false };
  }
  if (problem.status === 429) {
    return { message: 'Too many attempts. Wait a minute and try again.', offerPasswordReset: false };
  }
  return { message: problemMessage(problem, 'Sign-in failed. Try again.'), offerPasswordReset: false };
}
