import 'package:dio/dio.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:onlyshrooms/core/api_exception.dart';
import 'package:onlyshrooms/core/user_facing_error.dart';

void main() {
  test('unexpected errors hide details and include a hex code', () {
    final formatted = formatUserFacingError(Exception('secret boom'));

    expect(formatted, contains('Wystąpił błąd.'));
    expect(formatted, contains('Kod:'));
    expect(formatted, isNot(contains('secret boom')));
    expect(RegExp(r'Kod: [0-9A-F]{8}$').hasMatch(formatted), isTrue);
  });

  test('expected API messages stay visible and include a hex code', () {
    final error = DioException(
      requestOptions: RequestOptions(path: '/api/auth/login'),
      response: Response(
        requestOptions: RequestOptions(path: '/api/auth/login'),
        statusCode: 401,
        data: {'message': 'Nieprawidłowy e-mail lub hasło.'},
        headers: Headers.fromMap({
          'x-event-id': ['A1B2C3D4'],
        }),
      ),
      type: DioExceptionType.badResponse,
    );

    final formatted = formatUserFacingError(error);
    expect(formatted, 'Nieprawidłowy e-mail lub hasło. Kod: A1B2C3D4');
  });

  test('StateError messages stay visible', () {
    final formatted = formatUserFacingError(StateError('detail failed'));
    expect(formatted, contains('detail failed'));
    expect(formatted, contains('Kod:'));
  });

  test('wrapped API errors keep the request event id', () {
    final error = ApiException(
      'Nieprawidłowy e-mail lub hasło.',
      eventId: 'A1B2C3D4',
      statusCode: 401,
    );

    expect(
      formatUserFacingError(error),
      'Nieprawidłowy e-mail lub hasło. Kod: A1B2C3D4',
    );
  });

  test('wrapped 500 errors hide server details', () {
    final formatted = formatUserFacingError(
      const ApiException(
        'secret boom',
        eventId: 'A1B2C3D4',
        statusCode: 500,
      ),
    );
    expect(formatted, 'Wystąpił błąd. Kod: A1B2C3D4');
    expect(formatted, isNot(contains('secret boom')));
  });
}
