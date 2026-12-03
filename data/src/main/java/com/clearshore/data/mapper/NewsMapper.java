package com.clearshore.data.mapper;

import com.clearshore.data.entity.MediaFile;
import com.clearshore.data.entity.NewsItem;
import com.clearshore.data.generated.NewsProto;

import java.util.List;

public final class NewsMapper {

    private NewsMapper() {
    }

    public static NewsProto.NewsItem toProto(NewsItem news) {
        NewsProto.NewsItem.Builder builder = NewsProto.NewsItem.newBuilder()
            .setId(news.getId())
            .setTitle(CommonMapper.toLocalizedText(news.getTitleEn(), news.getTitleEs(), news.getTitleFr()))
            .setText(CommonMapper.toLocalizedText(news.getTextEn(), news.getTextEs(), news.getTextFr()))
            .setPublishedAt(CommonMapper.toTimestamp(news.getPublishedAt()))
            .setUpdatedAt(CommonMapper.toTimestamp(news.getUpdatedAt()));
        news.getFiles().forEach(file -> builder.addFiles(toProto(file)));
        return builder.build();
    }

    public static NewsProto.NewsList toProtoList(List<NewsItem> items) {
        return NewsProto.NewsList.newBuilder()
            .addAllItems(items.stream().map(NewsMapper::toProto).toList())
            .build();
    }

    private static NewsProto.MediaFile toProto(MediaFile file) {
        return NewsProto.MediaFile.newBuilder()
            .setOriginalFileName(file.getOriginalFileName())
            .setStoredFileName(file.getStoredFileName())
            .setContentType(file.getContentType())
            .build();
    }
}