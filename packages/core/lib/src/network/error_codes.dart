/// The codes of the server by which the apps decide (conventions, section 5). A test compares them
/// with that table. A code that is not here is shown with its text and its trace.
abstract final class ErrorCodes {
  static const sessionExpired = 'identity.session_expired';
  static const consentRequired = 'identity.consent_required';
  static const accountBlocked = 'identity.account_blocked';
  static const driverNotRegistered = 'identity.driver_not_registered';
  static const codeExpired = 'identity.code_expired';
  static const codeWrong = 'identity.code_wrong';
  static const openTripExists = 'identity.open_trip_exists';
  static const addressTypeTaken = 'identity.address_type_taken';
  static const addressLimitReached = 'identity.address_limit_reached';
  static const validationFailed = 'common.validation_failed';
  static const notFound = 'common.not_found';
  static const versionConflict = 'common.version_conflict';
  static const appUpdateRequired = 'common.app_update_required';
  static const rateLimited = 'common.rate_limited';
  static const temporarilyUnavailable = 'common.temporarily_unavailable';
  static const routeNotFound = 'catalog.route_not_found';
  static const outsideServiceArea = 'catalog.outside_service_area';
  static const estimateExpired = 'catalog.estimate_expired';
  static const serviceTypeUnavailable = 'catalog.service_type_unavailable';
  static const activeTripExists = 'trips.active_trip_exists';
  static const estimateUsed = 'trips.estimate_used';
  static const invalidTransition = 'trips.invalid_transition';
  static const ratingClosed = 'trips.rating_closed';
  static const alreadyRated = 'trips.already_rated';

  static const all = [
    sessionExpired,
    consentRequired,
    accountBlocked,
    driverNotRegistered,
    codeExpired,
    codeWrong,
    openTripExists,
    addressTypeTaken,
    addressLimitReached,
    validationFailed,
    notFound,
    versionConflict,
    appUpdateRequired,
    rateLimited,
    temporarilyUnavailable,
    routeNotFound,
    outsideServiceArea,
    estimateExpired,
    serviceTypeUnavailable,
    activeTripExists,
    estimateUsed,
    invalidTransition,
    ratingClosed,
    alreadyRated,
  ];
}
