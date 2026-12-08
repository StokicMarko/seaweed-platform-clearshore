package com.clearshore.data.entity;

import jakarta.persistence.Column;
import jakarta.persistence.Entity;
import jakarta.persistence.GeneratedValue;
import jakarta.persistence.GenerationType;
import jakarta.persistence.Id;
import jakarta.persistence.Table;

import java.math.BigDecimal;
import java.math.RoundingMode;
import java.time.Instant;

@Entity
@Table(name = "reference_adjustment")
public class ReferenceAdjustment {

  // NUMERIC(8, 2): at most 999999.99 up or down
  private static final BigDecimal MAX_KILOMETERS = new BigDecimal("999999.99");

  @Id
  @GeneratedValue(strategy = GenerationType.IDENTITY)
  private int id;

  @Column(name = "kilometers_changed", precision = 8, scale = 2)
  private BigDecimal kilometersChanged;

  private Instant publishedAt;

  // Id of the approved request. Unique, so a repeated create cannot make a second adjustment.
  @Column(name = "source_request_id")
  private Integer sourceRequestId;

  protected ReferenceAdjustment() {
  }

  public ReferenceAdjustment(double kilometersChanged, int sourceRequestId) {
    if (Double.isNaN(kilometersChanged) || Double.isInfinite(kilometersChanged)) {
      throw new IllegalArgumentException("Kilometers changed must be a number");
    }
    BigDecimal kilometers = BigDecimal.valueOf(kilometersChanged).setScale(2, RoundingMode.HALF_UP);
    if (kilometers.signum() == 0) {
      throw new IllegalArgumentException("Kilometers changed can not be 0");
    }
    if (kilometers.abs().compareTo(MAX_KILOMETERS) > 0) {
      throw new IllegalArgumentException("Kilometers changed must be at most " + MAX_KILOMETERS + " up or down");
    }
    this.kilometersChanged = kilometers;
    this.sourceRequestId = sourceRequestId;
    this.publishedAt = Instant.now();
  }

  public int getId() {
    return id;
  }

  public double getKilometersChanged() {
    return kilometersChanged.doubleValue();
  }

  public Instant getPublishedAt() {
    return publishedAt;
  }

  public Integer getSourceRequestId() {
    return sourceRequestId;
  }
}