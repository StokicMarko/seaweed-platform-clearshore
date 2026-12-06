package com.clearshore.data.entity;

import jakarta.persistence.Column;
import jakarta.persistence.Entity;
import jakarta.persistence.Id;
import jakarta.persistence.Table;

@Entity
@Table(name = "country")
public class Country {

  @Id
  private String code;

  @Column(name = "name_en")
  private String nameEn;
  @Column(name = "name_es")
  private String nameEs;
  @Column(name = "name_fr")
  private String nameFr;

  protected Country() {
  }

  public Country(String code, String nameEn, String nameEs, String nameFr) {
    this.code = code;
    this.nameEn = nameEn;
    this.nameEs = nameEs;
    this.nameFr = nameFr;
  }

  public String getCode() {
    return code;
  }

  public String getNameEn() {
    return nameEn;
  }

  public String getNameEs() {
    return nameEs;
  }

  public String getNameFr() {
    return nameFr;
  }
}