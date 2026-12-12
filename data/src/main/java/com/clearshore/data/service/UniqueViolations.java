package com.clearshore.data.service;

import java.sql.SQLException;

// Recognises a unique index conflict, so the services can report it as ALREADY_EXISTS.
final class UniqueViolations {

  private static final String UNIQUE_VIOLATION = "23505"; // PostgreSQL SQLSTATE

  private UniqueViolations() {
  }

  static boolean isUniqueViolation(Throwable error) {
    for (Throwable cause = error; cause != null; cause = cause.getCause()) {
      if (cause instanceof SQLException sql && UNIQUE_VIOLATION.equals(sql.getSQLState())) {
        return true;
      }
    }
    return false;
  }
}