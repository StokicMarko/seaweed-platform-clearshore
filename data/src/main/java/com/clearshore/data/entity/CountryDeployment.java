package com.clearshore.data.entity;

import jakarta.persistence.Column;
import jakarta.persistence.Entity;
import jakarta.persistence.GeneratedValue;
import jakarta.persistence.GenerationType;
import jakarta.persistence.Id;
import jakarta.persistence.JoinColumn;
import jakarta.persistence.ManyToOne;
import jakarta.persistence.Table;

import java.math.BigDecimal;
import java.math.RoundingMode;
import java.time.Instant;

@Entity
@Table(name = "country_deployment")
public class CountryDeployment {

  // NUMERIC(8, 2): at most 999999.99
  private static final BigDecimal MAX_KILOMETERS = new BigDecimal("999999.99");

  @Id
  @GeneratedValue(strategy = GenerationType.IDENTITY)
  private int id;

  // Read only here: the seed makes one row per country, so a deployment never changes its country.
  @ManyToOne(optional = false)
  @JoinColumn(name = "country_code", updatable = false)
  private Country country;

  @Column(name = "kilometers_of_mesh", precision = 8, scale = 2)
  private BigDecimal kilometersOfMesh;

  @Column(name = "number_of_devices")
  private int numberOfDevices;

  // Null = no photo.
  private String photo;

  @Column(name = "info_en")
  private String infoEn;
  @Column(name = "info_es")
  private String infoEs;
  @Column(name = "info_fr")
  private String infoFr;

  private Instant publishedAt;
  private Instant updatedAt;

  protected CountryDeployment() {
  }

  public CountryDeployment(Country country, double kilometersOfMesh, int numberOfDevices, String photo,
      String infoEn, String infoEs, String infoFr) {
    this.country = country;
    this.publishedAt = Instant.now();
    replaceData(kilometersOfMesh, numberOfDevices, photo, infoEn, infoEs, infoFr);
  }

  // Replaces all the data, so repeating the same call gives the same result.
  public void replaceData(double kilometersOfMesh, int numberOfDevices, String photo,
      String infoEn, String infoEs, String infoFr) {
    if (Double.isNaN(kilometersOfMesh) || Double.isInfinite(kilometersOfMesh) || kilometersOfMesh < 0) {
      throw new IllegalArgumentException("Kilometers of mesh must be 0 or more");
    }
    BigDecimal kilometers = BigDecimal.valueOf(kilometersOfMesh).setScale(2, RoundingMode.HALF_UP);
    if (kilometers.compareTo(MAX_KILOMETERS) > 0) {
      throw new IllegalArgumentException("Kilometers of mesh must be at most " + MAX_KILOMETERS);
    }
    if (numberOfDevices < 0) {
      throw new IllegalArgumentException("Number of devices must be 0 or more");
    }
    if (photo != null && photo.isBlank()) {
      throw new IllegalArgumentException("A photo needs a stored file name");
    }
    this.kilometersOfMesh = kilometers;
    this.numberOfDevices = numberOfDevices;
    this.photo = photo;
    this.infoEn = infoEn;
    this.infoEs = infoEs;
    this.infoFr = infoFr;
    this.updatedAt = Instant.now();
  }

  public int getId() {
    return id;
  }

  public Country getCountry() {
    return country;
  }

  public double getKilometersOfMesh() {
    return kilometersOfMesh.doubleValue();
  }

  public int getNumberOfDevices() {
    return numberOfDevices;
  }

  public String getPhoto() {
    return photo;
  }

  public String getInfoEn() {
    return infoEn;
  }

  public String getInfoEs() {
    return infoEs;
  }

  public String getInfoFr() {
    return infoFr;
  }

  public Instant getPublishedAt() {
    return publishedAt;
  }

  public Instant getUpdatedAt() {
    return updatedAt;
  }
}