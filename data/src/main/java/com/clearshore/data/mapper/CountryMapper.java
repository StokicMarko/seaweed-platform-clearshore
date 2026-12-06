package com.clearshore.data.mapper;

import com.clearshore.data.entity.CountryDeployment;
import com.clearshore.data.generated.CountryProto;

import java.util.List;

public final class CountryMapper {

  private CountryMapper() {
  }

  public static CountryProto.CountryDeployment toProto(CountryDeployment deployment) {
    CountryProto.CountryDeployment.Builder builder = CountryProto.CountryDeployment.newBuilder()
        .setId(deployment.getId())
        .setCountryCode(deployment.getCountry().getCode())
        .setName(CommonMapper.toLocalizedText(
            deployment.getCountry().getNameEn(),
            deployment.getCountry().getNameEs(),
            deployment.getCountry().getNameFr()))
        .setKilometersOfMesh(deployment.getKilometersOfMesh())
        .setNumberOfDevices(deployment.getNumberOfDevices())
        .setInfo(CommonMapper.toLocalizedText(
            deployment.getInfoEn(), deployment.getInfoEs(), deployment.getInfoFr()));
    if (deployment.getPhoto() != null) {
      builder.setPhotoStoredFileName(deployment.getPhoto());
    }
    return builder.build();
  }

  public static CountryProto.CountryDeploymentList toProtoList(List<CountryDeployment> deployments) {
    return CountryProto.CountryDeploymentList.newBuilder()
        .addAllItems(deployments.stream().map(CountryMapper::toProto).toList())
        .build();
  }
}